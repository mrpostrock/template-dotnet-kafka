using Core.Application.Exceptions;
using FluentValidation;
using Kafka.Client.Configuration;
using Kafka.Client.Exceptions;
using KafkaFlow;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Polly;
using Polly.Retry;

namespace Infrastructure.Middlewares;

public class ExceptionHandleMiddleware : IMessageMiddleware
{
    private readonly ILogger<ExceptionHandleMiddleware> _logger;
    private AsyncRetryPolicy RetryPolicy { get; }

    public ExceptionHandleMiddleware(
        IOptions<MiddlewareRetryConfiguration> retryOptions,
        IDateTimeProvider dateTimeProvider,
        ILogger<ExceptionHandleMiddleware> logger
    )
    {
        _logger = logger;
        RetryPolicy = Policy.Handle<CustomExceptionForRetry>()
            .WaitAndRetryAsync(retryOptions.Value.RetryCount, retryAttempt =>
            {
                _logger.LogInformation("Processing failed, retrying... {RetryAttempt}", retryAttempt);

                var fromSeconds = TimeSpan.FromSeconds(Math.Pow(2, retryAttempt));
                return fromSeconds;
            });
    }

    public async Task Invoke(IMessageContext context, MiddlewareDelegate next)
    {
        try
        {
            await RetryPolicy.ExecuteAsync(async () => { await next(context); });
        }
        catch (ValidationException e)
        {
            _logger.LogWarning(e, "{Message}", e.Message);
        }
        catch (JsonSchemaValidationException e)
        {
            _logger.LogError(e, "{Message}", e.Message);
            throw;
        }
        catch (Exception e)
        {
            _logger.LogError(e, "Unexpected exception has occurred. Message: {Message}", e.Message);
            context.ConsumerContext.Pause([new TopicPartition(context.ConsumerContext.Topic, context.ConsumerContext.Partition)]);
            
            throw;
        }
    }
}

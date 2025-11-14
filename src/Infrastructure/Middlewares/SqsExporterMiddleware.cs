using System.Text;
using AwsSqs.Client.Notification;
using AwsSqs.Client.Providers;
using KafkaFlow;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json.Linq;

namespace Infrastructure.Middlewares;

public class SqsExporterMiddleware(IAwsSqsProvider sqsProvider, ILogger<SqsExporterMiddleware> logger) : IMessageMiddleware
{
    public async Task Invoke(IMessageContext context, MiddlewareDelegate next)
    {
        try
        {
            await next(context);
        }
        catch (Exception e)
        {
            var offset = context.ConsumerContext.Offset;
            var messageId = GetMessageIds(context.Message.Value as byte[]);

            var exceptionDetails = new ExceptionDetails
            {
                Message = e.Message,
                InnerException = e,
                Type = e.GetType().Name,
            };

            var sqsMessage = new NotificationMessage(
                offset,
                messageId,
                Encoding.UTF8.GetString(context.Message.Value as byte[] ?? []),
                exceptionDetails
            );
            
            try
            {
                await sqsProvider.SendMessageAsync(sqsMessage, CancellationToken.None);
            }
            catch (Exception exception)
            {
                logger.LogError(exception, "Error sending message to SQS, {Message}", exception.Message);
            }
        }
    }
    
    private string? GetMessageIds(byte[]? rawMessage)
    {
        if (rawMessage is null)
            return null;
		
        var message = Encoding.UTF8.GetString(rawMessage);
        var startIndex = message.IndexOf('{');

        if (startIndex == -1)
            return null;
		
        var jsonPayload = message[startIndex..];
        var json = JObject.Parse(jsonPayload);
		
        try
        {
            var messageId = json["EventUuid"]?.ToString();

            return messageId;
        }
        catch (Exception e)
        {
            logger.LogWarning(e, "Error while getting message id and replay id from message");
            return null;
        }
    }
}
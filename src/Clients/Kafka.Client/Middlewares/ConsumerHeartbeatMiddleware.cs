using KafkaFlow;

namespace Kafka.Client.Middlewares;

public class ConsumerHeartbeatMiddleware(IDateTimeProvider dateTimeProvider) : IMessageMiddleware
{
    public static DateTime LastMessageAt { get; private set; } = DateTime.UtcNow;

    public Task Invoke(IMessageContext context, MiddlewareDelegate next)
    {
        LastMessageAt = dateTimeProvider.UtcNow;
        return next(context);
    }
}
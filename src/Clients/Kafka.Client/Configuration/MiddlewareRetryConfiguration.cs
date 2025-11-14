namespace Kafka.Client.Configuration;

public class MiddlewareRetryConfiguration
{
    public const string SectionName = nameof(MiddlewareRetryConfiguration);

    public int RetryCount { get; set; } = 2;
}
using Infrastructure.Configuration;
using Infrastructure.Providers;
using Kafka.Client.Middlewares;
using KafkaFlow.Consumers;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Infrastructure.HealthChecks;

public class KafkaHealthCheck(IConsumerAccessor consumerAccessor, ILogger<KafkaHealthCheck> logger, IDateProvider dateProvider, IOptions<HealthCheckConfiguration> options) : IHealthCheck
{
    private readonly HealthCheckConfiguration _configuration = options.Value;
    
    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = new())
    {
        try
        {
            var consumers = consumerAccessor.All.ToList();
            var lastHeartBeatTime = ConsumerHeartbeatMiddleware.LastMessageAt;
            
            var timeSinceLastHeartbeat = dateProvider.UtcNow - lastHeartBeatTime;
            if (timeSinceLastHeartbeat > TimeSpan.FromSeconds(_configuration.LastHeatBeatThreshold))
                logger.LogWarning("Last consumer heartbeat time was at {Time}", lastHeartBeatTime.ToString("g"));

            if (consumers.Count == 0)
                return HealthCheckResult.Unhealthy("No kafka consumers registered");

            var issues = new List<object>();
            foreach (var consumer in consumers)
            {
                if (consumer.Status == ConsumerStatus.Stopped)
                {
                    logger.LogWarning("consumer is stopped");
                    continue;
                }

                var lagInfos = consumer.GetTopicPartitionsLag();
                issues.AddRange(
                    from lagInfo in lagInfos
                    where lagInfo.Lag > _configuration.MaximumTopicLag
                    select new
                    {
                        lagInfo.Lag,
                        lagInfo.Partition,
                        consumer.ConsumerName,
                    }
                );
            }

            if (issues.Count == 0)
                return HealthCheckResult.Healthy("All kafka consumers are healthy");

            if (issues.Count >= 1)
                return HealthCheckResult.Unhealthy("Kafka issues detected", data: issues.ToDictionary(_ => Guid.NewGuid().ToString(), x => x));
        }
        catch (Exception e)
        {
            logger.LogError(e, "Unexpected error has occurred while kafka health check: {Message}", e.Message);
            return HealthCheckResult.Unhealthy("Unexpected error has occured", e);
        }
        
        return HealthCheckResult.Healthy("All kafka consumers are healthy");
    }
}
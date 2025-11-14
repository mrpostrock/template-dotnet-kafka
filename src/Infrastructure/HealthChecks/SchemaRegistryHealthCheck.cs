using Confluent.SchemaRegistry;
using Kafka.Client.Configuration;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Infrastructure.HealthChecks;

public class SchemaRegistryHealthCheck(ISchemaRegistryClient registryClient, IOptions<KafkaConfigurationOptions> kafkaConfiguration, ILogger<SchemaRegistryHealthCheck> logger) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = new())
    {
        var topicName = kafkaConfiguration.Value.TopicName;
        var subjectName = $"{topicName}-value".ToLowerInvariant();

        try
        {
            var schema = await registryClient.GetLatestSchemaAsync(subjectName);
            return schema is null ? HealthCheckResult.Unhealthy("Required schema not found") : HealthCheckResult.Healthy("Schema registry is available");
        }
        catch (SchemaRegistryException e)
        {
            return HealthCheckResult.Unhealthy($"Required schema not found: {e.Message}");
        }
        catch (Exception e)
        {
            logger.LogError(e, "Unexpected error has occurred while schema registry check: {Message}", e.Message);
            return HealthCheckResult.Unhealthy("Unexpected error has occurred while schema registry check");
        }
    }
}
using KafkaFlow;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace Worker.Consumer;

public class Worker(
    IKafkaBus bus,
    HealthCheckService healthCheckService,
    ILogger<Worker> logger
) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await bus.StartAsync(stoppingToken);
    }

    private async Task ExecuteInternal()
    {
        var healthCheckReport = await healthCheckService.CheckHealthAsync(CancellationToken.None);

        switch (healthCheckReport.Status)
        {
            case HealthStatus.Healthy:
            {
                logger.LogInformation("All checks have passed");
                return;
            }
            case HealthStatus.Unhealthy:
            {
                foreach (var entry in healthCheckReport.Entries.Where(x => x.Value.Status.Equals(HealthStatus.Unhealthy)))
                    logger.LogWarning("Unhealthy component: {Key}, Description: {Desc}, with data: {Data}", entry.Key, entry.Value.Description, GetHealthData(entry.Value));
                return;
            }
            default:
                throw new ArgumentOutOfRangeException();
        }
    }

    private static string GetHealthData(HealthReportEntry entry)
    {
        var message = string.Join(", ", entry.Data.Select(x => $"{x.Value}"));
        return message;
    }

    public override async Task StopAsync(CancellationToken stoppingToken)
    {
        await bus.StopAsync();
        await base.StopAsync(stoppingToken);
    }
}
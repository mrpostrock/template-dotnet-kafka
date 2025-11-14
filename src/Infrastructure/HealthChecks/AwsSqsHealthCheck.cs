using System.Net;
using Amazon.SQS;
using Amazon.SQS.Model;
using AwsSqs.Client.Config;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Infrastructure.HealthChecks;

public class AwsSqsHealthCheck(IAmazonSQS sqsClient, IOptions<AwsSqsConfiguration> options, ILogger<AwsSqsHealthCheck> logger) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = new())
    {
        try
        {
            var result = await sqsClient.GetQueueAttributesAsync(new GetQueueAttributesRequest {QueueUrl = options.Value.QueueUrl}, cancellationToken);
            
            return result.HttpStatusCode is HttpStatusCode.OK ? 
                HealthCheckResult.Healthy("Amazon SQS returned successfully.") : 
                HealthCheckResult.Unhealthy("Amazon SQS returned successfully.");
        }
        catch (Exception e)
        {
            logger.LogError(e, "There was a problem connecting to the SQS service. {Message}", e.Message);
            return HealthCheckResult.Unhealthy("There was a problem connecting to the SQS service.", e);
        }
    }
}
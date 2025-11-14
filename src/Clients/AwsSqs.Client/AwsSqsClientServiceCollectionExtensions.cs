using Amazon.SQS;
using AwsSqs.Client.Clients;
using AwsSqs.Client.Config;
using AwsSqs.Client.Providers;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace AwsSqs.Client;

public static class AwsSqsClientServiceCollectionExtensions
{
    public static IServiceCollection AddAwsSqsClient(
        this IServiceCollection services,
        IHostEnvironment builderEnvironment)
    {
        services.AddOptions<AwsSqsConfiguration>()
            .BindConfiguration(AwsSqsConfiguration.SectionName)
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddSingleton<IAwsSqsProvider, AwsSqsProvider>();
        
        services.AddSingleton<IAmazonSQS>(sp =>
        {
            var logger = sp.GetRequiredService<ILogger<FakeAmazonSqs>>();

            if (builderEnvironment.IsEnvironment("Local"))
                return new FakeAmazonSqs(logger);
            
            return new AmazonSQSClient();
        });
      
        return services;
    }
}
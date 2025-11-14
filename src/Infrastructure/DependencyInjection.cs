using Core.Application;
using Core.Application.IntegrationEventsHandlers;
using Core.Application.IntegrationEventsHandlers.Validators;
using Core.Application.Integrations.Events;
using Infrastructure.Configuration;
using Infrastructure.HealthChecks;
using Infrastructure.Middlewares;
using Infrastructure.Providers;
using Kafka.Client.Configuration;
using Kafka.Client.Extensions;
using Kafka.Client.Middlewares;
using KafkaFlow;
using KafkaFlow.Configuration;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Serilog;
using Serilog.Sinks.Elasticsearch;

namespace Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection serviceCollection, ConfigurationManager builderConfiguration, IHostEnvironment builderEnvironment)
    {
        var options = builderConfiguration
                          .GetSection(KafkaConfigurationOptions.SectionName)
                          .Get<KafkaConfigurationOptions>()
                      ?? new KafkaConfigurationOptions();

        serviceCollection.AddKafkaFlow(options, clusterBuilder =>
            {
                clusterBuilder
                    .AddConsumer(
                        options.TopicName,
                        options.GroupId,
                        middleware =>
                        {
                            middleware.Add<SqsExporterMiddleware>();
                            middleware.Add<ExceptionHandleMiddleware>();
                            middleware.Add<MandatoryFieldsValidatorMiddleware>();
                            middleware.AddSchemaRegistryJsonSerializer<MainKafkaIntegrationEvent>()
                                // .Add<SchemaValidationMiddleware>()
                                .AddTypedHandlers(builder => builder.AddHandler<MainKafkaIntegrationEventHandler>());
                        });

                if (!builderEnvironment.IsEnvironment("Local"))
                {
                    clusterBuilder.WithSecurityInformation(si =>
                    {
                        si.SecurityProtocol = SecurityProtocol.SaslSsl;
                        si.SaslMechanism = SaslMechanism.Plain;

                        si.SaslPassword = options.KafkaAuthenticationOptions.Password;
                        si.SaslUsername = options.KafkaAuthenticationOptions.UserName;
                        si.EnableSslCertificateVerification = true;
                    });
                }
            })
            .AddSingleton<IKafkaBus>(sp => sp.CreateKafkaBus());

        serviceCollection.AddLogging(builderConfiguration, builderEnvironment);
        serviceCollection.AddSingleton<IDateProvider, DateProvider>();

        return serviceCollection;
    }

    private static IServiceCollection AddLogging(this IServiceCollection serviceCollection, ConfigurationManager builderConfiguration, IHostEnvironment builderEnvironment)
    {
        serviceCollection.AddSerilog((_, lc) =>
        {
            var loggerConfiguration = lc.ReadFrom.Configuration(builderConfiguration);
            
            var applicationName = builderConfiguration.GetSection("NewRelic").GetSection("AppName").Value;
            
            if (!builderEnvironment.IsEnvironment("local"))
                loggerConfiguration
                    .WriteTo
                    .NewRelicLogs(applicationName:applicationName);
        });

        return serviceCollection;
    }

    public static IServiceCollection AddApplication(this IServiceCollection serviceCollection)
    {
        serviceCollection.AddSingleton<MessageValidator>();
        serviceCollection.AddSingleton<ITemplateProvider,  TemplateProvider>();
        
        return serviceCollection;
    }

    public static IServiceCollection AddServicesHealthCheck(this IServiceCollection serviceCollection)
    {
        serviceCollection.AddOptions<HealthCheckConfiguration>()
            .BindConfiguration(HealthCheckConfiguration.SectionName);

        serviceCollection.AddHealthChecks()
            .AddCheck<SchemaRegistryHealthCheck>("schema-registry-health-check")
            .AddCheck<KafkaHealthCheck>("kafka-health-check")
            .AddCheck<AwsSqsHealthCheck>("aws-sqs-health-check") ;
        
        return serviceCollection;
    }
}
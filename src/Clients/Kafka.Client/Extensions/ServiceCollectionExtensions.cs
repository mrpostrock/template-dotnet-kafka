using Confluent.SchemaRegistry;
using Confluent.SchemaRegistry.Serdes;
using Kafka.Client.Configuration;
using Kafka.Client.Middlewares;
using KafkaFlow;
using KafkaFlow.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Acks = KafkaFlow.Acks;
using AutoOffsetReset = KafkaFlow.AutoOffsetReset;

namespace Kafka.Client.Extensions;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddKafkaFlowProducer<TMessage>(this IServiceCollection services,
        KafkaConfigurationOptions options, string producerName, string? kafkaTopic = null)
    {
        services.AddSingleton<ISchemaRegistryClient>(_ =>
        {
            var config = new SchemaRegistryConfig
            {
                Url = options.SchemaRegistryEndpoint
            };

            return new CachedSchemaRegistryClient(config);
        });

        services.AddKafka(configurationBuilder => configurationBuilder
            .AddCluster(clusterConfigurationBuilder =>
                {
                    clusterConfigurationBuilder
                        .WithBrokers(options.BrokerEndpoints)
                        .WithSchemaRegistry(config =>
                        {
                            config.Url = options.SchemaRegistryEndpoint;
                        })
                        .AddProducer(producerName, producerConfigurationBuilder => producerConfigurationBuilder
                            .DefaultTopic(kafkaTopic ?? options.TopicName)
                            .AddMiddlewares(middlewaresConfigurationBuilder => middlewaresConfigurationBuilder
                                // .Add<SchemaValidationMiddleware>()
                                .AddSchemaRegistryJsonSerializer<TMessage>(new JsonSerializerConfig() 
                                { AutoRegisterSchemas = false, UseLatestVersion = true })
                            )
                            .WithAcks(Acks.Leader)
                        );
                }
            )
        );

        return services;
    }

    /// <summary>
    /// Core cluster configuration for Kafka
    /// </summary>
    private static IClusterConfigurationBuilder ConfigureClusterBase(
        IClusterConfigurationBuilder clusterConfig,
        KafkaConfigurationOptions options)
    {
            clusterConfig.WithSchemaRegistry(schemaRegistry =>
            {
                schemaRegistry.Url = options.SchemaRegistryEndpoint;
                
                if (!options.SchemaRegistryBasicAuthUserInfo.Equals("n/a", StringComparison.InvariantCultureIgnoreCase))
                    schemaRegistry.BasicAuthUserInfo = options.SchemaRegistryBasicAuthUserInfo;
            });

        return clusterConfig.WithBrokers(options.BrokerEndpoints);
    }

    /// <summary>
    /// Method to register Kafka consumer
    /// </summary>
    public static IClusterConfigurationBuilder AddConsumer(
        this IClusterConfigurationBuilder clusterConfig,
        string kafkaTopic,
        string groupId,
        Action<IConsumerMiddlewareConfigurationBuilder>? configureMiddlewares = null)
    {
        clusterConfig.AddConsumer(consumerConfigurationBuilder =>
            consumerConfigurationBuilder
                .Topic(kafkaTopic)
                .WithGroupId(groupId)
                .WithWorkersCount(1)
                .WithBufferSize(1)
                .WithAutoOffsetReset(AutoOffsetReset.Earliest)
                .AddMiddlewares(middleware =>
                {
                    middleware.Add<ScopeTracingMiddleware>();
                    middleware.Add<StatsTracingMiddleware>();
                    middleware.Add<ConsumerHeartbeatMiddleware>();

                    // Custom middleware for specific consumers
                    configureMiddlewares?.Invoke(middleware);
                })
        );

        return clusterConfig;
    }

    /// <summary>
    /// Method to register KafkaFlow (common for producers and consumers)
    /// </summary>
    public static IServiceCollection AddKafkaFlow(
        this IServiceCollection services,
        KafkaConfigurationOptions options,
        Action<IClusterConfigurationBuilder> configureCluster)
    {
        services.AddKafka(configurationBuilder =>
            configurationBuilder
                .AddCluster(clusterConfig =>
                {
                    ConfigureClusterBase(clusterConfig, options);
                    configureCluster(clusterConfig);
                })
        );

        services.AddSingleton<IKafkaBus>(serviceProvider => serviceProvider.CreateKafkaBus());
        services.AddOptions<MiddlewareRetryConfiguration>()
            .BindConfiguration(MiddlewareRetryConfiguration.SectionName)
            .ValidateDataAnnotations()
            .ValidateOnStart();
        
        services.AddOptions<KafkaConfigurationOptions>()
            .BindConfiguration(KafkaConfigurationOptions.SectionName)
            .ValidateDataAnnotations()
            .ValidateOnStart();

        return services;
    }
}
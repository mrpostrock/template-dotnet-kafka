using Kafka.Client.Configuration;
using Kafka.Client.Extensions;
using Worker.Producer.IntegrationEvent;

var builder = Host.CreateApplicationBuilder(args);

builder.Configuration
    .AddJsonFile($"appsettings.{builder.Environment.EnvironmentName}.json")
    .AddEnvironmentVariables();

builder.Services.AddHostedService<Worker.Producer.Worker>();

builder.Services.AddOptions<KafkaConfigurationOptions>()
	.BindConfiguration(KafkaConfigurationOptions.SectionName)
	.ValidateDataAnnotations()
	.ValidateOnStart();

var config = builder.Configuration
	.GetSection(KafkaConfigurationOptions.SectionName)
	.Get<KafkaConfigurationOptions>() ?? new KafkaConfigurationOptions();

builder.Services.AddKafkaFlowProducer<MainKafkaIntegrationEvent>(config, "customer-events");

var host = builder.Build();
host.Run();

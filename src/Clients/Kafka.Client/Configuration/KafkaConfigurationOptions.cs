using System.ComponentModel.DataAnnotations;

namespace Kafka.Client.Configuration;

public class KafkaConfigurationOptions
{
	public const string SectionName = nameof(KafkaConfigurationOptions);

	/// <summary>
	/// List of Kafka brokers
	/// </summary>
	[Required(AllowEmptyStrings = false)]
	[MinLength(1)]
	public string[] BrokerEndpoints { get; set; }

	/// <summary>
	/// Schema registry endpoint
	/// </summary>
	[Required(AllowEmptyStrings = false)]
	public string SchemaRegistryEndpoint { get; set; }

	/// <summary>
	/// The name of the main Kafka topic
	/// </summary>
	[Required(AllowEmptyStrings = false)]
	public string TopicName { get; set; }

	/// <summary>
	/// Consumer group id
	/// </summary>
	[Required(AllowEmptyStrings = false)]
	public string GroupId { get; set; }

	/// <summary>
	/// The admin dashboard topic name. If not set, the admin dashboard will be disabled.
	/// </summary>
	public string AdminMessagesTopic { get; set; } = string.Empty;

	/// <summary>
	/// The telemetry topic name. If not set, the telemetry will be disabled.
	/// </summary>
	public string TelemetryTopic { get; set; } = string.Empty;

	public KafkaAuthenticationOptions KafkaAuthenticationOptions { get; set; }
	
	[Required(AllowEmptyStrings = false)]
	public string SchemaRegistryBasicAuthUserInfo { get; set; }
}

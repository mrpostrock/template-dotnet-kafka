using Newtonsoft.Json;

namespace Core.Application.Integrations.Events;

public class MainKafkaIntegrationEvent
{
	[JsonProperty("Type")]
	public string Type { get; set; }
}

using Newtonsoft.Json;

namespace Worker.Producer.IntegrationEvent;

public class MainKafkaIntegrationEvent
{
	[JsonProperty("Type")]
	public string Type { get; set; }
}

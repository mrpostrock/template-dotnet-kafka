using System.Diagnostics;
using System.Text;
using KafkaFlow;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json.Linq;

namespace Kafka.Client.Middlewares;

public class ScopeTracingMiddleware(ILogger<ScopeTracingMiddleware> logger) : IMessageMiddleware
{
	public async Task Invoke(IMessageContext context, MiddlewareDelegate next)
	{
		var messageId = GetMessageIds(context.Message.Value as byte[]);

		var scopeData = new Dictionary<string, object>
		{
			["Message-Id"] = !string.IsNullOrWhiteSpace(messageId) ? messageId : Guid.NewGuid().ToString(),
			["TopicName"] = context.ConsumerContext.Topic,
			["Offset"] = context.ConsumerContext.Offset,
			["Partition"] = context.ConsumerContext.Partition
		};
		
		using var activity = new Activity("KafkaProcessingMessage");
		activity.Start();
		activity.SetTag("messaging.group.id", context.ConsumerContext.GroupId);
			
		using (logger.BeginScope(scopeData))
			await next(context);
			
		activity.Stop();
	}

	private static string? GetMessageIds(byte[]? rawMessage)
	{
		if (rawMessage is null)
			return null;
		
		var message = Encoding.UTF8.GetString(rawMessage);
		var startIndex = message.IndexOf('{');

		if (startIndex == -1)
			return null;
		
		var jsonPayload = message[startIndex..];
		var json = JObject.Parse(jsonPayload);
		
		var messageId = json["EventUuid"]?.ToString();

		return messageId;
	}
}

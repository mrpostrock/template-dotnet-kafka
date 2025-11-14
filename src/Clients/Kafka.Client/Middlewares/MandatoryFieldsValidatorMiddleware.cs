using System.Text;
using Kafka.Client.Exceptions;
using KafkaFlow;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json.Linq;

namespace Kafka.Client.Middlewares;

public class MandatoryFieldsValidatorMiddleware(ILogger<MandatoryFieldsValidatorMiddleware> logger) : IMessageMiddleware
{
    private readonly Dictionary<string, bool> _mandatoryFields = new()
    {
        { "Type", true }
    };
    
    public async Task Invoke(IMessageContext context, MiddlewareDelegate next)
    {
        var message = Encoding.UTF8.GetString(context.Message.Value as byte[] ?? []);
        var startIndex = message.IndexOf('{');

        if (startIndex < 0)
        {
            logger.LogError("Invalid message: {message}", message);
            throw new MandatoryFieldsValidationException("Incorrect message format");
        }
        
        var messagePayload = JObject.Parse(message[startIndex..]);
        var validationIssues = new List<string>(_mandatoryFields.Count);

        foreach (var mandatoryField in _mandatoryFields)
        {
            if (!messagePayload.ContainsKey(mandatoryField.Key))
                validationIssues.Add($"Missing mandatory field: {mandatoryField.Key}");
            
            if (mandatoryField.Value && messagePayload.ContainsKey(mandatoryField.Key) && messagePayload[mandatoryField.Key]?.Type == JTokenType.Null)
                validationIssues.Add($"Missing value for mandatory non nullable field: {mandatoryField.Key}");
        }

        if (validationIssues.Count != 0)
        {
            logger.LogError("Mandatory fields validation failed: {@validationIssues}", validationIssues);
            throw new MandatoryFieldsValidationException(string.Join(Environment.NewLine, validationIssues));
        }
        
        await next(context);
    }
}
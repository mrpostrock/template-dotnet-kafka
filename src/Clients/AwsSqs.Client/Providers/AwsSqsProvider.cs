using Amazon.SQS;
using Amazon.SQS.Model;
using AwsSqs.Client.Config;
using AwsSqs.Client.Notification;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Newtonsoft.Json;

namespace AwsSqs.Client.Providers;

public class AwsSqsProvider(IAmazonSQS sqsClient, IOptions<AwsSqsConfiguration> providerOptions, ILogger<AwsSqsProvider> logger) : IAwsSqsProvider
{
    /// <summary>
    /// Sends a structured message to the SQS queue using the SqsMessage model
    /// </summary>
    /// <param name="message">Message object (SqsMessage)</param>
    /// <param name="cancellationToken"></param>
    public async Task SendMessageAsync(NotificationMessage message, CancellationToken cancellationToken)
    {
        try
        {
            var messageBody = JsonConvert.SerializeObject(message);
            var sendMessageRequest = new SendMessageRequest
            {
                QueueUrl = providerOptions.Value.QueueUrl,
                MessageBody = messageBody
            };

            var response = await sqsClient.SendMessageAsync(sendMessageRequest, cancellationToken);
            logger.LogInformation("Message sent successfully to sqs. SQS message id: {ResponseMessageId}", response.MessageId);
        }
        catch (Exception ex)
        {
            logger.LogError("Failed to send message: {ExceptionMessage}", ex.Message);
        }
    }
}
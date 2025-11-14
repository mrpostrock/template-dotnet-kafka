using Amazon.SQS;
using Amazon.SQS.Model;
using AwsSqs.Client.Config;
using AwsSqs.Client.Notification;
using AwsSqs.Client.Providers;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Moq;
using Newtonsoft.Json;
using LogLevel = Microsoft.Extensions.Logging.LogLevel;

namespace AwsSqs.Client.Tests;

[TestFixture]
public class AwsSqsProviderTests
{
    private Mock<IAmazonSQS> _sqsClientMock;
    private Mock<IOptions<AwsSqsConfiguration>> _optionsMock;
    private Mock<ILogger<AwsSqsProvider>> _loggerMock;
    private AwsSqsProvider _provider;

    [SetUp]
    public void SetUp()
    {
        _sqsClientMock = new Mock<IAmazonSQS>();
        _optionsMock = new Mock<IOptions<AwsSqsConfiguration>>();
        _loggerMock = new Mock<ILogger<AwsSqsProvider>>();

        _optionsMock.Setup(o => o.Value).Returns(new AwsSqsConfiguration { QueueUrl = "https://test-queue-url" });

        _provider = new AwsSqsProvider(_sqsClientMock.Object, _optionsMock.Object, _loggerMock.Object);
    }

    [Test]
    public async Task SendMessageAsync_Success_LogsInformation()
    {
        // Arrange
        var exceptionDetails = new ExceptionDetails
        {
            Type = "None",
            Message = "No error",
            InnerException = new Exception("None")
        };
        var notification = new NotificationMessage(0, null, string.Empty, exceptionDetails);

        var sendMessageResponse = new SendMessageResponse { MessageId = "msg-123" };
        _sqsClientMock
            .Setup(s => s.SendMessageAsync(It.IsAny<SendMessageRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(sendMessageResponse);

        // Act
        await _provider.SendMessageAsync(notification, CancellationToken.None);

        // Assert
        _sqsClientMock.Verify(s => s.SendMessageAsync(It.Is<SendMessageRequest>(r =>
            r.QueueUrl == "https://test-queue-url" &&
            r.MessageBody == JsonConvert.SerializeObject(notification)
        ), It.IsAny<CancellationToken>()), Times.Once);

        _sqsClientMock.Verify(s => s.SendMessageAsync(It.IsAny<SendMessageRequest>(), It.IsAny<CancellationToken>()), Times.Once);

        _loggerMock.Verify(
            x => x.Log(
                LogLevel.Information,
                It.IsAny<EventId>(),
                It.Is<It.IsAnyType>((v, t) => v.ToString()!.Contains("Message sent successfully")),
                null,
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.Once);
    }

    [Test]
    public async Task SendMessageAsync_Exception_LogsError()
    {
        // Arrange
        var exceptionDetails = new ExceptionDetails
        {
            Type = "TestException",
            Message = "Test error",
            InnerException = new Exception("Test inner")
        };
        var notification = new NotificationMessage(0, null, string.Empty, exceptionDetails);

        _sqsClientMock
            .Setup(s => s.SendMessageAsync(It.IsAny<SendMessageRequest>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new Exception("SQS error"));

        // Act
        await _provider.SendMessageAsync(notification, CancellationToken.None);

        // Assert
        _loggerMock.Verify(
            x => x.Log(
                LogLevel.Error,
                It.IsAny<EventId>(),
                It.Is<It.IsAnyType>((v, t) => v.ToString()!.Contains("Failed to send message")),
                It.IsAny<Exception>(),
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.Once);
    }
}
using System.Text;
using AwsSqs.Client.Notification;
using AwsSqs.Client.Providers;
using Infrastructure.Middlewares;
using KafkaFlow;
using Microsoft.Extensions.Logging;
using Moq;

namespace Infrastructure.Tests.Middleware;

[TestFixture]
public class SqsExporterMiddlewareTests
{
    private Mock<IAwsSqsProvider> _mockSqsProvider;
    private Mock<ILogger<SqsExporterMiddleware>> _mockLogger;
    private SqsExporterMiddleware _middleware;

    [SetUp]
    public void Setup()
    {
        _mockSqsProvider = new Mock<IAwsSqsProvider>();
        _mockLogger = new Mock<ILogger<SqsExporterMiddleware>>();
        _middleware = new SqsExporterMiddleware(_mockSqsProvider.Object, _mockLogger.Object);
    }

    [Test]
    public async Task Invoke_ShouldCallNext_WhenNoExceptionOccurs()
    {
        // Arrange
        var mockContext = new Mock<IMessageContext>();
        MiddlewareDelegate next = _ => Task.CompletedTask;

        // Act
        await _middleware.Invoke(mockContext.Object, next);

        // Assert
        _mockSqsProvider.Verify(p => p.SendMessageAsync(It.IsAny<NotificationMessage>(), It.IsAny<CancellationToken>()), Times.Never);
        _mockLogger.VerifyNoOtherCalls();
    }

    [Test]
    public async Task Invoke_ShouldSendMessageToSqs_WhenExceptionOccurs()
    {
        // Arrange
        var mockContext = new Mock<IMessageContext>();
        var mockConsumerContext = new Mock<IConsumerContext>();
        
        mockConsumerContext.SetupGet(c => c.Offset).Returns(123);
        mockContext.SetupGet(c => c.ConsumerContext).Returns(mockConsumerContext.Object);
        
        const string originalPayload = "{\"EventUuid\": \"event-456\"}";
        var messageFake = new Message(string.Empty, Encoding.UTF8.GetBytes(originalPayload));
        mockContext.SetupGet(c => c.Message).Returns(messageFake);

        MiddlewareDelegate next = _ => throw new InvalidOperationException("Test exception");
        
        // Act
        await _middleware.Invoke(mockContext.Object, next);

        // Assert
        _mockSqsProvider.Verify(p => p.SendMessageAsync(It.Is<NotificationMessage>(m =>
            m.Offset == 123 &&
            m.MessageId == "event-456" &&
            m.Exception.Message.Equals("Test exception", StringComparison.InvariantCultureIgnoreCase) &&
            m.OriginalPayload.Equals(originalPayload, StringComparison.InvariantCultureIgnoreCase)
        ), CancellationToken.None));

        _mockLogger.VerifyNoOtherCalls();
    }

    [Test]
    public async Task Invoke_ShouldLogError_WhenSqsProviderThrowsException()
    {
        // Arrange
        var mockContext = new Mock<IMessageContext>();
        var mockConsumerContext = new Mock<IConsumerContext>();
        mockConsumerContext.SetupGet(c => c.Offset).Returns(123);
        mockContext.SetupGet(c => c.ConsumerContext).Returns(mockConsumerContext.Object);

        var messageFake = new Message(string.Empty, "{\"EventUuid\": \"event-456\"}"u8.ToArray());
        mockContext.SetupGet(c => c.Message).Returns(messageFake);

        MiddlewareDelegate next = _ => throw new InvalidOperationException("Test exception");

        _mockSqsProvider
            .Setup(p => p.SendMessageAsync(It.IsAny<NotificationMessage>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new Exception("SQS send error"));

        // Act
        await _middleware.Invoke(mockContext.Object, next);

        // Assert
        _mockLogger.Verify(l => l.Log(LogLevel.Error, 
            It.IsAny<EventId>(), 
            It.Is<It.IsAnyType>((o, t) => o.ToString().Contains("Error sending message to SQS, SQS send error")),
            It.IsAny<Exception>(), 
            It.IsAny<Func<It.IsAnyType, Exception, string>>()));
    }
}
using System.Text;
using Kafka.Client.Middlewares;
using KafkaFlow;
using Microsoft.Extensions.Logging;
using Moq;
using Newtonsoft.Json.Linq;

namespace Kafka.Client.Tests.Middlewares;

public class ScopeTracingMiddlewareTests
{
    private Mock<ILogger<ScopeTracingMiddleware>> _loggerMock;
    private ScopeTracingMiddleware _middleware;
    private Mock<MiddlewareDelegate> _nextMock;
    private readonly object? _offset = (long)123;

    [SetUp]
    public void SetUp()
    {
        _loggerMock = new Mock<ILogger<ScopeTracingMiddleware>>();
        _middleware = new ScopeTracingMiddleware(_loggerMock.Object);
        _nextMock = new Mock<MiddlewareDelegate>();
    }
    
    [Test]
    public async Task Invoke_WhenMessageValid_CreatesScopeAndCallsNext()
    {
        // Arrange
        var messageId = Guid.NewGuid().ToString();
        var rawMessage = CreateMessage(messageId);
        var messageContext = CreateMessageContext("TestTopic", 123, 1, rawMessage);
        
        // Act
        await _middleware.Invoke(messageContext, _nextMock.Object);

        // Assert
        _loggerMock.Verify(l => l.BeginScope(It.Is<Dictionary<string, object>>(scope =>
            scope["Message-Id"].Equals(messageId) &&
            scope["TopicName"].Equals("TestTopic") &&
            scope["Offset"].Equals(_offset) &&
            scope["Partition"].Equals(1)
        )), Times.Once);

        _nextMock.Verify(next => next(messageContext), Times.Once);
    }
    
    [Test]
    public async Task Invoke_WhenMessageIsNull_GeneratesNewMessageId()
    {
        // Arrange
        var messageContext = CreateMessageContext("TestTopic", 123, 1, null);
        
        // Act
        await _middleware.Invoke(messageContext, _nextMock.Object);

        // Assert
        _loggerMock.Verify(l => l.BeginScope(It.Is<Dictionary<string, object>>(scope =>
            !string.IsNullOrWhiteSpace((string)scope["Message-Id"]) &&
            scope["TopicName"].Equals("TestTopic") &&
            scope["Offset"].Equals(_offset) &&
            scope["Partition"].Equals(1)
        )), Times.Once);

        _nextMock.Verify(next => next(messageContext), Times.Once);
    }
    
    [Test]
    public async Task Invoke_WhenMessageDoesNotContainJson_ReturnsNullReplayIdAndMessageId()
    {
        // Arrange
        var invalidMessage = "Invalid message format"u8.ToArray();
        var messageContext = CreateMessageContext("TestTopic", 123, 1, invalidMessage);
        
        // Act
        await _middleware.Invoke(messageContext, _nextMock.Object);

        // Assert
        _loggerMock.Verify(l => l.BeginScope(It.Is<Dictionary<string, object>>(scope =>
            !string.IsNullOrWhiteSpace((string)scope["Message-Id"]) &&
            scope["TopicName"].Equals("TestTopic") &&
            scope["Offset"].Equals(_offset) &&
            scope["Partition"].Equals(1)
        )), Times.Once);

        _nextMock.Verify(next => next(messageContext), Times.Once);
    }
    
    [Test]
    public async Task Invoke_WhenNextThrowsException_PassThrough()
    {
        // Arrange
        var rawMessage = CreateMessage("MessageId1");
        var messageContext = CreateMessageContext("TestTopic", 123, 1, rawMessage);
        var exception = new Exception("Test exception");
        
        _nextMock.Setup(next => next(messageContext)).ThrowsAsync(exception);

        // Act & Assert
        Assert.ThrowsAsync<Exception>(async () => await _middleware.Invoke(messageContext, _nextMock.Object));
    }
    
    private static IMessageContext CreateMessageContext(string topicName, int offset, int partition, object message)
    {
        var fakeHeaders = new MessageHeaders();
        var fakeMessage = new Message(null, message);

        var mockConsumerContext = new Mock<IConsumerContext>();
        mockConsumerContext.SetupGet(x => x.Topic).Returns(topicName);
        mockConsumerContext.SetupGet(x => x.Offset).Returns(offset);
        mockConsumerContext.SetupGet(x => x.Partition).Returns(partition);

        var mockMessageContext = new Mock<IMessageContext>();
        mockMessageContext.SetupGet(x => x.ConsumerContext).Returns(mockConsumerContext.Object);
        mockMessageContext.SetupGet(x => x.Headers).Returns(fakeHeaders);
        mockMessageContext.SetupGet(x => x.Message).Returns(fakeMessage);

        return mockMessageContext.Object;
    }
    
    private static byte[] CreateMessage(string? messageId)
    {
        var payload = new JObject
        {
            ["EventUuid"] = messageId
        };
        return Encoding.UTF8.GetBytes(payload.ToString());
    }
}
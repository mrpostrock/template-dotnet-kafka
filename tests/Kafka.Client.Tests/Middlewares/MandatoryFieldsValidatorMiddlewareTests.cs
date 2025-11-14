using System.Text;
using Kafka.Client.Exceptions;
using Kafka.Client.Middlewares;
using KafkaFlow;
using Microsoft.Extensions.Logging;
using Moq;
using Newtonsoft.Json.Linq;

namespace Kafka.Client.Tests.Middlewares;

public class MandatoryFieldsValidatorMiddlewareTests
{
    private Mock<ILogger<MandatoryFieldsValidatorMiddleware>> _mockLogger;
    private MandatoryFieldsValidatorMiddleware _middleware;

    [SetUp]
    public void Setup()
    {
        _mockLogger = new Mock<ILogger<MandatoryFieldsValidatorMiddleware>>();
        _middleware = new MandatoryFieldsValidatorMiddleware(_mockLogger.Object);
    }

    [Test]
    public async Task Invoke_ShouldCallNext_WhenAllMandatoryFieldsArePresent()
    {
        // Arrange
        var mockContext = new Mock<IMessageContext>();
        var messagePayload = new JObject
        {
            { "Type", "test-type" }
        };
        
        var message = new Message(null, Encoding.UTF8.GetBytes(messagePayload.ToString()));
        mockContext
            .SetupGet(c => c.Message)
            .Returns(message);

        var nextCalled = false;

        // Act
        await _middleware.Invoke(mockContext.Object, Next);

        // Assert
        Assert.That(nextCalled, Is.True, "The next middleware delegate was not called.");
        _mockLogger.Verify(l => l.Log(
            It.IsAny<LogLevel>(),
            It.IsAny<EventId>(),
            It.IsAny<It.IsAnyType>(),
            It.IsAny<Exception>(),
            It.IsAny<Func<It.IsAnyType, Exception, string>>()), Times.Never, "Logger should not have logged any errors in the happy path.");
        return;

        Task Next(IMessageContext context)
        {
            nextCalled = true;
            return Task.CompletedTask;
        }
    }
    
    [Test]
    public void Invoke_ShouldThrowException_WhenMandatoryFieldsAreMissing()
    {
        // Arrange
        var mockContext = new Mock<IMessageContext>();
        var messagePayload = new JObject
        {
            // Missing mandatory fields, e.g., "Type"
        };
        var message = new Message(null, Encoding.UTF8.GetBytes(messagePayload.ToString()));
        mockContext
            .SetupGet(c => c.Message)
            .Returns(message);

        MiddlewareDelegate next = _ => Task.CompletedTask;

        // Act & Assert
        var exception = Assert.ThrowsAsync<MandatoryFieldsValidationException>(async () =>
            await _middleware.Invoke(mockContext.Object, next));

        Assert.That(exception.Message, Does.Contain("Missing mandatory field: Type"));

        _mockLogger.Verify(l => l.Log(
            LogLevel.Error,
            It.IsAny<EventId>(),
            It.Is<It.IsAnyType>((o, t) => o.ToString().Contains("Mandatory fields validation failed")),
            It.IsAny<Exception>(),
            It.IsAny<Func<It.IsAnyType, Exception, string>>()), Times.Once);
    }
    
    [Test]
    public void Invoke_ShouldThrowException_WhenValueForNonNullableFieldMissing()
    {
        // Arrange
        var mockContext = new Mock<IMessageContext>();
        var messagePayload = new JObject
        {
            { "Type", null },
        };
        var message = new Message(null, Encoding.UTF8.GetBytes(messagePayload.ToString()));
        mockContext
            .SetupGet(c => c.Message)
            .Returns(message);

        MiddlewareDelegate next = _ => Task.CompletedTask;

        // Act & Assert
        var exception = Assert.ThrowsAsync<MandatoryFieldsValidationException>(async () =>
            await _middleware.Invoke(mockContext.Object, next));

        Assert.That(exception.Message, Does.Contain("Missing value for mandatory non nullable field: Type"));

        _mockLogger.Verify(l => l.Log(
            LogLevel.Error,
            It.IsAny<EventId>(),
            It.Is<It.IsAnyType>((o, t) => o.ToString().Contains("Mandatory fields validation failed")),
            It.IsAny<Exception>(),
            It.IsAny<Func<It.IsAnyType, Exception, string>>()), Times.Once);
    }

    [Test]
    public void Invoke_ShouldThrowException_WhenMessageIsEmpty()
    {
        // Arrange
        var mockContext = new Mock<IMessageContext>();
        var message = new  Message(null, Encoding.UTF8.GetBytes(string.Empty));
        mockContext
            .SetupGet(c => c.Message)
            .Returns(message); // Empty message

        MiddlewareDelegate next = _ => Task.CompletedTask;

        // Act & Assert
        var exception = Assert.ThrowsAsync<MandatoryFieldsValidationException>(async () =>
            await _middleware.Invoke(mockContext.Object, next));

        _mockLogger.Verify(l => l.Log(
            LogLevel.Error,
            It.IsAny<EventId>(),
            It.Is<It.IsAnyType>((o, t) => o.ToString().Contains("Invalid message")),
            It.IsAny<Exception>(),
            It.IsAny<Func<It.IsAnyType, Exception, string>>()), Times.Once);
    }

    [Test]
    public void Invoke_ShouldThrowException_WhenMessageIsNull()
    {
        // Arrange
        var mockContext = new Mock<IMessageContext>();
        var message = new  Message(null, null);
        mockContext
            .SetupGet(c => c.Message)
            .Returns(message);

        MiddlewareDelegate next = _ => Task.CompletedTask;

        // Act & Assert
        Assert.ThrowsAsync<MandatoryFieldsValidationException>(async () =>
            await _middleware.Invoke(mockContext.Object, next));

        _mockLogger.Verify(l => l.Log(
            LogLevel.Error,
            It.IsAny<EventId>(),
            It.Is<It.IsAnyType>((o, t) => o.ToString().Contains("Invalid message")),
            It.IsAny<Exception>(),
            It.IsAny<Func<It.IsAnyType, Exception, string>>()), Times.Once);
    }

    [Test]
    public void Invoke_ShouldLogWarning_WhenMessageIsInvalidJson()
    {
        // Arrange
        var mockContext = new Mock<IMessageContext>();

        var invalidMessage = new Message(null, "Invalid JSON"u8.ToArray());
        mockContext
            .SetupGet(c => c.Message)
            .Returns(invalidMessage);

        MiddlewareDelegate next = _ => Task.CompletedTask;

        // Act & Assert
        var exception = Assert.ThrowsAsync<MandatoryFieldsValidationException>(async () =>
            await _middleware.Invoke(mockContext.Object, next));

        _mockLogger.Verify(l => l.Log(
            LogLevel.Error,
            It.IsAny<EventId>(),
            It.Is<It.IsAnyType>((o, t) => o.ToString().Contains("Invalid message")),
            It.IsAny<Exception>(),
            It.IsAny<Func<It.IsAnyType, Exception, string>>()), Times.Once);
    }
}
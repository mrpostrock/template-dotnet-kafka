using Core.Application.Exceptions;
using FluentValidation;
using Infrastructure.Middlewares;
using Kafka.Client.Configuration;
using KafkaFlow;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Moq;

namespace Infrastructure.Tests.Middleware;

[TestFixture]
public class ExceptionHandleMiddlewareTests
{
    private Mock<ILogger<ExceptionHandleMiddleware>> _loggerMock;
    private Mock<IMessageContext> _messageContextMock;
    private Mock<MiddlewareDelegate> _nextDelegateMock;
    private Mock<IDateTimeProvider> _dateTimeProviderMock;
    private ExceptionHandleMiddleware _middleware;


    [SetUp]
    public void SetUp()
    {
        _loggerMock = new Mock<ILogger<ExceptionHandleMiddleware>>();
        _messageContextMock = new Mock<IMessageContext>();
        _dateTimeProviderMock = new Mock<IDateTimeProvider>();
        _nextDelegateMock = new Mock<MiddlewareDelegate>();

        var retryOptionsMock = new Mock<IOptions<MiddlewareRetryConfiguration>>();
        retryOptionsMock.Setup(o => o.Value)
            .Returns(new MiddlewareRetryConfiguration { RetryCount = 3 });

        var consumerContextMock = new Mock<IConsumerContext>();
        _messageContextMock.Setup(c => c.ConsumerContext).Returns(consumerContextMock.Object);

        _middleware = new ExceptionHandleMiddleware(retryOptionsMock.Object, _dateTimeProviderMock.Object, _loggerMock.Object);
    }

    [Test]
    public async Task Invoke_WhenNoException_RunsSuccessfully()
    {
        // Arrange
        _nextDelegateMock.Setup(n => n.Invoke(_messageContextMock.Object))
            .Returns(Task.CompletedTask);

        // Act
        await _middleware.Invoke(_messageContextMock.Object, _nextDelegateMock.Object);

        // Assert
        _nextDelegateMock.Verify(n => n.Invoke(_messageContextMock.Object), Times.Once);
        _loggerMock.VerifyNoOtherCalls(); // Ensures no logs are added when no exception occurs
    }

    [Test]
    public async Task Invoke_WhenServiceUnavailableException_RetriesAndLogsError()
    {
        // Arrange
        var serviceUnavailableException = new CustomExceptionForRetry("Service is unavailable");
        _nextDelegateMock.SetupSequence(n => n.Invoke(_messageContextMock.Object))
            .Throws(serviceUnavailableException)
            .Throws(serviceUnavailableException)
            .Throws(serviceUnavailableException)
            .Throws(serviceUnavailableException);

        // Act
        Assert.ThrowsAsync<CustomExceptionForRetry>(async () => await _middleware.Invoke(_messageContextMock.Object, _nextDelegateMock.Object));

        // Assert
        _nextDelegateMock.Verify(n => n.Invoke(_messageContextMock.Object), Times.Exactly(4));
        _loggerMock.Verify(l => l.Log(
                It.Is<LogLevel>(x => x == LogLevel.Error),
                It.IsAny<EventId>(),
                It.IsAny<It.IsAnyType>(),
                It.IsAny<CustomExceptionForRetry>(),
                It.IsAny<Func<It.IsAnyType, Exception, string>>()),
            Times.Once
        );
        _messageContextMock.Verify(m => m.ConsumerContext.Pause(It.IsAny<IReadOnlyList<TopicPartition>>()), Times.Once);
    }
    
    [Test]
    public async Task Invoke_WhenValidationException_LogsError()
    {
        // Arrange
        var validationException = new ValidationException("Validation error");
        _nextDelegateMock.Setup(n => n.Invoke(_messageContextMock.Object))
            .Throws(validationException);

        // Act
        await _middleware.Invoke(_messageContextMock.Object, _nextDelegateMock.Object);

        // Assert
        _nextDelegateMock.Verify(n => n.Invoke(_messageContextMock.Object), Times.Exactly(1));
        _loggerMock.Verify(l => l.Log(
                It.Is<LogLevel>(x => x == LogLevel.Warning),
                It.IsAny<EventId>(),
                It.IsAny<It.IsAnyType>(),
                validationException,
                It.IsAny<Func<It.IsAnyType, Exception, string>>()),
            Times.Once
        );
        _messageContextMock.Verify(m => m.ConsumerContext.Pause(), Times.Never);
    }
    
    [Test]
    public async Task Invoke_WhenMultipleFailures_RetryPolicyLogsProperly()
    {
        // Arrange
        var serviceUnavailableException = new CustomExceptionForRetry("Service failure");
        _nextDelegateMock.SetupSequence(n => n.Invoke(_messageContextMock.Object))
            .Throws(serviceUnavailableException)
            .Throws(serviceUnavailableException)
            .Returns(Task.CompletedTask);

        // Act
        await _middleware.Invoke(_messageContextMock.Object, _nextDelegateMock.Object);

        // Assert
        _nextDelegateMock.Verify(n => n.Invoke(_messageContextMock.Object), Times.Exactly(3));
        
        _loggerMock.Verify(l => l.Log(
                It.Is<LogLevel>(x => x == LogLevel.Information),
                It.IsAny<EventId>(),
                It.IsAny<It.IsAnyType>(),
                It.IsAny<CustomExceptionForRetry>(),
                It.IsAny<Func<It.IsAnyType, Exception, string>>()),
            Times.AtLeast(2)
        );
    }
}
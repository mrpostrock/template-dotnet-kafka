using Kafka.Client.Middlewares;
using KafkaFlow;
using Moq;

namespace Kafka.Client.Tests.Middlewares;

[TestFixture]
public class ConsumerHeartbeatMiddlewareTests
{
    private Mock<IDateTimeProvider> _mockDateTimeProvider;
    private ConsumerHeartbeatMiddleware _middleware;

    [SetUp]
    public void Setup()
    {
        _mockDateTimeProvider = new Mock<IDateTimeProvider>();
        _middleware = new ConsumerHeartbeatMiddleware(_mockDateTimeProvider.Object);
    }

    [Test]
    public async Task Invoke_ShouldCallNextMiddleware()
    {
        // Arrange
        var mockContext = new Mock<IMessageContext>();
        var nextCalled = false;

        MiddlewareDelegate next = context =>
        {
            nextCalled = true;
            return Task.CompletedTask;
        };

        // Act
        await _middleware.Invoke(mockContext.Object, next);

        // Assert
        Assert.That(nextCalled, Is.True, "The next middleware delegate was not called.");
    }

    [Test]
    public async Task Invoke_ShouldUpdateLastMessageAt()
    {
        // Arrange
        var mockContext = new Mock<IMessageContext>();
        var expectedTime = new DateTime(2023, 10, 1, 12, 0, 0, DateTimeKind.Utc);

        // Set up the mock date time provider to return a specific time when UtcNow is called
        _mockDateTimeProvider.Setup(p => p.UtcNow).Returns(expectedTime);

        MiddlewareDelegate next = context => Task.CompletedTask;

        // Act
        await _middleware.Invoke(mockContext.Object, next);

        // Assert
        Assert.That(ConsumerHeartbeatMiddleware.LastMessageAt, Is.EqualTo(expectedTime));
    }
}
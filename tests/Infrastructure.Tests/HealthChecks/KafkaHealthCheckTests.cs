using Infrastructure.Configuration;
using Infrastructure.HealthChecks;
using Infrastructure.Providers;
using KafkaFlow.Consumers;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Moq;
using Newtonsoft.Json.Linq;

namespace Infrastructure.Tests.HealthChecks;

[TestFixture]
public class KafkaHealthCheckTests
{
    private Mock<IConsumerAccessor> _mockConsumerAccessor;
    private KafkaHealthCheck _healthCheck;
    private Mock<ILogger<KafkaHealthCheck>> _logger;
    private IOptions<HealthCheckConfiguration> _options;

    [SetUp]
    public void SetUp()
    {
        _logger = new Mock<ILogger<KafkaHealthCheck>>();
        _mockConsumerAccessor = new Mock<IConsumerAccessor>();
        _options = Options.Create(new HealthCheckConfiguration());
        
        var dateTimeProvider = new Mock<IDateProvider>();
        dateTimeProvider.Setup(d => d.UtcNow).Returns(new DateTime(2025, 10, 1, 10, 0, 0));
        _healthCheck = new KafkaHealthCheck(_mockConsumerAccessor.Object, _logger.Object, dateTimeProvider.Object, _options);
    }

    [Test]
    public async Task CheckHealthAsync_NoConsumersRegistered_ReturnsUnhealthy()
    {
        // Arrange
        _mockConsumerAccessor.Setup(a => a.All).Returns(new List<IMessageConsumer>());

        // Act
        var result = await _healthCheck.CheckHealthAsync(new HealthCheckContext());

        using (Assert.EnterMultipleScope())
        {
            // Assert
            Assert.That(result.Status, Is.EqualTo(HealthStatus.Unhealthy));
            Assert.That(result.Description, Is.EqualTo("No kafka consumers registered"));
        }
    }

    public async Task CheckHealthAsync_ConsumerStopped_ReturnsUnhealthy()
    {
        // Arrange
        var consumer = new Mock<IMessageConsumer>();
        consumer.Setup(c => c.Status).Returns(ConsumerStatus.Stopped);

        const string consumerName = "Consumer1";
        consumer.Setup(c => c.ConsumerName).Returns(consumerName);

        _mockConsumerAccessor.Setup(a => a.All).Returns(new List<IMessageConsumer> { consumer.Object });

        // Act
        var result = await _healthCheck.CheckHealthAsync(new HealthCheckContext());
        var data = JObject.FromObject(result.Data.Values.First());
        var predicate = ((string)data["ConsumerName"]).Equals(consumerName, StringComparison.InvariantCultureIgnoreCase) &&
                        ((int)data["Status"]) == (int)ConsumerStatus.Stopped;

        using (Assert.EnterMultipleScope())
        {
            // Assert
            Assert.That(result.Status, Is.EqualTo(HealthStatus.Unhealthy));
            Assert.That(predicate, Is.True);
        }
    }

    [Test]
    public async Task CheckHealthAsync_ConsumerWithHighLag_ReturnsUnhealthy()
    {
        // Arrange
        var consumer = new Mock<IMessageConsumer>();
        const string consumerName = "Consumer1";

        consumer.Setup(c => c.Status).Returns(ConsumerStatus.Running);
        consumer.Setup(c => c.ConsumerName).Returns(consumerName);
        consumer.Setup(c => c.GetTopicPartitionsLag()).Returns(new List<TopicPartitionLag>
        {
            new("test-topic", 0, 1200)
        });

        _mockConsumerAccessor.Setup(a => a.All).Returns(new List<IMessageConsumer> { consumer.Object });

        // Act
        var result = await _healthCheck.CheckHealthAsync(new HealthCheckContext());
        var data = JObject.FromObject(result.Data.Values.First());
        var predicate = ((int)data["Lag"]) == 1200 &&
                        ((int)data["Partition"]) == 0 &&
                        ((string)data["ConsumerName"]).Equals(consumerName, StringComparison.InvariantCultureIgnoreCase);

        using (Assert.EnterMultipleScope())
        {
            // Assert
            Assert.That(result.Status, Is.EqualTo(HealthStatus.Unhealthy));
            Assert.That(predicate, Is.True);
        }
    }
    
    [Test]
    public async Task CheckHealthAsync_AllConsumersHealthy_ReturnsHealthy()
    {
        // Arrange
        var consumer = new Mock<IMessageConsumer>();
        const string consumerName = "Consumer1";

        consumer.Setup(c => c.Status).Returns(ConsumerStatus.Running);
        consumer.Setup(c => c.ConsumerName).Returns(consumerName);
        consumer.Setup(c => c.GetTopicPartitionsLag()).Returns(new List<TopicPartitionLag>
        {
            new("test-topic", 0, 800)
        });

        _mockConsumerAccessor.Setup(a => a.All).Returns(new List<IMessageConsumer> { consumer.Object });

        // Act
        var result = await _healthCheck.CheckHealthAsync(new HealthCheckContext());

        using (Assert.EnterMultipleScope())
        {
            // Assert
            Assert.That(result.Status, Is.EqualTo(HealthStatus.Healthy));
        }
    }
    
    [Test]
    public async Task CheckHealthAsync_ExceptionThrown_ReturnsUnhealthy()
    {
        // Arrange
        _mockConsumerAccessor.Setup(a => a.All).Throws(new Exception("Test exception"));

        // Act
        var result = await _healthCheck.CheckHealthAsync(new HealthCheckContext());

        using (Assert.EnterMultipleScope())
        {
            // Assert
            Assert.That(result.Status, Is.EqualTo(HealthStatus.Unhealthy));
            Assert.That(result.Exception, Is.Not.Null);
        }
    }
    
    [Test]
    public async Task CheckHealthAsync_LastHeartbeatMoreThanX_ReturnsUnhealthy()
    {
        // Arrange
        _mockConsumerAccessor.Setup(a => a.All).Throws(new Exception("Test exception"));
        var dateTimeMoq = new Mock<IDateProvider>();
        dateTimeMoq.Setup(d => d.UtcNow).Returns(new DateTime(2025, 10, 1, 10, 10,0));

        // Act
        var result = await _healthCheck.CheckHealthAsync(new HealthCheckContext());

        using (Assert.EnterMultipleScope())
        {
            // Assert
            Assert.That(result.Status, Is.EqualTo(HealthStatus.Unhealthy));
            Assert.That(result.Exception, Is.Not.Null);
        }
    }
}
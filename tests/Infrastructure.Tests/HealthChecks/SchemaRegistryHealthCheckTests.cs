using Confluent.SchemaRegistry;
using Infrastructure.HealthChecks;
using Kafka.Client.Configuration;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Moq;

namespace Infrastructure.Tests.HealthChecks;

public class SchemaRegistryHealthCheckTests
{
    private Mock<ISchemaRegistryClient> _registryClientMock;
    private Mock<IOptions<KafkaConfigurationOptions>> _kafkaConfigurationMock;
    private Mock<ILogger<SchemaRegistryHealthCheck>> _loggerMock;

    private SchemaRegistryHealthCheck _healthCheck;

    private readonly string _testTopicName = "TestTopic";

    [SetUp]
    public void Setup()
    {
        // Mock dependencies
        _registryClientMock = new Mock<ISchemaRegistryClient>();
        _kafkaConfigurationMock = new Mock<IOptions<KafkaConfigurationOptions>>();
        _loggerMock = new Mock<ILogger<SchemaRegistryHealthCheck>>();

        // Set up KafkaConfigurationOptions
        var kafkaConfigOptions = new KafkaConfigurationOptions { TopicName = _testTopicName };
        _kafkaConfigurationMock.Setup(x => x.Value).Returns(kafkaConfigOptions);

        // Initialize the health check
        _healthCheck = new SchemaRegistryHealthCheck(
            _registryClientMock.Object,
            _kafkaConfigurationMock.Object,
            _loggerMock.Object);
    }
    
    [Test]
    public async Task CheckHealthAsync_SchemaExists_ReturnsHealthy()
    {
        // Arrange
        var subjectName = $"{_testTopicName}-value".ToLowerInvariant();
        var mockSchema = new RegisteredSchema(subjectName, 1, 1, "{}", SchemaType.Json, []);

        _registryClientMock
            .Setup(x => x.GetLatestSchemaAsync(subjectName))
            .ReturnsAsync(mockSchema);

        // Act
        var result = await _healthCheck.CheckHealthAsync(new HealthCheckContext());

        using (Assert.EnterMultipleScope())
        {
            // Assert
            Assert.That(result.Status, Is.EqualTo(HealthStatus.Healthy));
            Assert.That(result.Description, Is.EqualTo("Schema registry is available"));
        }
    }
    
    [Test]
    public async Task CheckHealthAsync_SchemaIsNull_ReturnsUnhealthy()
    {
        // Arrange
        var subjectName = $"{_testTopicName}-value".ToLowerInvariant();

        _registryClientMock
            .Setup(x => x.GetLatestSchemaAsync(subjectName))
            .ReturnsAsync((RegisteredSchema)null);

        // Act
        var result = await _healthCheck.CheckHealthAsync(new HealthCheckContext());

        using (Assert.EnterMultipleScope())
        {
            // Assert
            Assert.That(result.Status, Is.EqualTo(HealthStatus.Unhealthy));
            Assert.That(result.Description, Is.EqualTo("Required schema not found"));
        }
    }
    
    [Test]
    public async Task CheckHealthAsync_ExceptionThrown_ReturnsUnhealthy()
    {
        // Arrange
        var subjectName = $"{_testTopicName}-value".ToLowerInvariant();

        var exception = new Exception("Test exception");
        _registryClientMock
            .Setup(x => x.GetLatestSchemaAsync(subjectName))
            .ThrowsAsync(exception);

        // Act
        var result = await _healthCheck.CheckHealthAsync(new HealthCheckContext());

        // Assert
        Assert.That(result.Status, Is.EqualTo(HealthStatus.Unhealthy));
        _loggerMock.Verify(x => x.Log(
                It.Is<LogLevel>(x => x == LogLevel.Error),
                It.IsAny<EventId>(),
                It.IsAny<It.IsAnyType>(),
                exception,
                It.IsAny<Func<It.IsAnyType, Exception, string>>()
            ),
            Times.Once);
    }
}
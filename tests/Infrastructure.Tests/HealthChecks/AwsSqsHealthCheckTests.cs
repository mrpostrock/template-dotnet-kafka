using System.Net;
using Amazon.SQS;
using Amazon.SQS.Model;
using AwsSqs.Client.Config;
using Infrastructure.HealthChecks;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Moq;

namespace Infrastructure.Tests.HealthChecks;

[TestFixture]
public class AwsSqsHealthCheckTests
{
    private Mock<IAmazonSQS> _mockSqsClient;
    private Mock<IOptions<AwsSqsConfiguration>> _mockOptions;
    private Mock<ILogger<AwsSqsHealthCheck>> _mockLogger;
    private AwsSqsHealthCheck _healthCheck;

    [SetUp]
    public void Setup()
    {
        _mockSqsClient = new Mock<IAmazonSQS>();
        _mockOptions = new Mock<IOptions<AwsSqsConfiguration>>();
        _mockLogger = new Mock<ILogger<AwsSqsHealthCheck>>();

        _mockOptions.Setup(o => o.Value).Returns(new AwsSqsConfiguration
        {
            QueueUrl = "test-queue"
        });

        _healthCheck = new AwsSqsHealthCheck(_mockSqsClient.Object, _mockOptions.Object, _mockLogger.Object);
    }

    [Test]
    public async Task CheckHealthAsync_ShouldReturnHealthy_WhenSqsReturnsOkStatus()
    {
        // Arrange
        var mockAttributesResponse = new GetQueueAttributesResponse()
        {
            HttpStatusCode = HttpStatusCode.OK
        };

        _mockSqsClient
            .Setup(sqs => sqs.GetQueueAttributesAsync(It.IsAny<GetQueueAttributesRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(mockAttributesResponse);

        // Act
        var result = await _healthCheck.CheckHealthAsync(new HealthCheckContext());

        using (Assert.EnterMultipleScope())
        {
            // Assert
            Assert.That(result.Status, Is.EqualTo(HealthStatus.Healthy));
            Assert.That(result.Description, Is.EqualTo("Amazon SQS returned successfully."));
        }
    }

    [Test]
    public async Task CheckHealthAsync_ShouldReturnUnhealthy_WhenSqsReturnsNonOkStatus()
    {
        // Arrange
        var mockAttributesResponse = new GetQueueAttributesResponse()
        {
            HttpStatusCode = HttpStatusCode.BadRequest
        };

        _mockSqsClient
            .Setup(sqs => sqs.GetQueueAttributesAsync(It.IsAny<GetQueueAttributesRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(mockAttributesResponse);

        // Act
        var result = await _healthCheck.CheckHealthAsync(new HealthCheckContext());

        using (Assert.EnterMultipleScope())
        {
            // Assert
            Assert.That(result.Status, Is.EqualTo(HealthStatus.Unhealthy));
            Assert.That(result.Description, Is.EqualTo("Amazon SQS returned successfully."));
        }
    }

    [Test]
    public async Task CheckHealthAsync_ShouldReturnUnhealthyAndLogError_WhenExceptionIsThrown()
    {
        // Arrange
        var exception = new Exception("An unexpected error occurred.");

        _mockSqsClient
            .Setup(sqs => sqs.GetQueueAttributesAsync(It.IsAny<GetQueueAttributesRequest>(), It.IsAny<CancellationToken>()))
            .Throws(exception);

        // Act
        var result = await _healthCheck.CheckHealthAsync(new HealthCheckContext());

        using (Assert.EnterMultipleScope())
        {
            // Assert
            Assert.That(result.Status, Is.EqualTo(HealthStatus.Unhealthy));
            Assert.That(result.Description, Is.EqualTo("There was a problem connecting to the SQS service."));
            Assert.That(result.Exception, Is.EqualTo(exception));
        }

        _mockLogger.Verify(
            logger => logger.Log(
                LogLevel.Error,
                It.IsAny<EventId>(),
                It.Is<It.IsAnyType>((v, t) => v.ToString().Contains("There was a problem connecting to the SQS service.")),
                exception,
                It.IsAny<Func<It.IsAnyType, Exception, string>>()),
            Times.Once
        );
    }
}
using Infrastructure.Providers;

namespace Infrastructure.Tests.Providers;

[TestFixture]
public class DateProviderTests
{
    private IDateProvider _dateProvider;

    [SetUp]
    public void Setup()
    {
        _dateProvider = new DateProvider();
    }

    [Test]
    public void UtcNow_ShouldReturnCurrentUtcTime()
    {
        // Arrange
        var beforeNow = DateTime.UtcNow;

        // Act
        var actualUtcNow = _dateProvider.UtcNow;

        var afterNow = DateTime.UtcNow;

        // Assert
        Assert.That(actualUtcNow, Is.GreaterThanOrEqualTo(beforeNow));
        Assert.That(actualUtcNow, Is.LessThanOrEqualTo(afterNow));
    }
}
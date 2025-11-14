namespace Infrastructure.Providers;

public class DateProvider : IDateProvider
{
    public DateTime UtcNow => DateTime.UtcNow;
}
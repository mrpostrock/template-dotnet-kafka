namespace Infrastructure.Providers;

public interface IDateProvider
{
    DateTime UtcNow { get; }
}
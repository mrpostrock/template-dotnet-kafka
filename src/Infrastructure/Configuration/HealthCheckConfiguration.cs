namespace Infrastructure.Configuration;

public class HealthCheckConfiguration
{
    public static string SectionName => nameof(HealthCheckConfiguration);
    
    /// <summary>
    /// Maximum time since last kafka topic heartbeat in seconds
    /// </summary>
    public int LastHeatBeatThreshold { get; set; } = 2 * 60;
    
    /// <summary>
    /// Maximum kafka topic lag
    /// </summary>
    public int MaximumTopicLag { get; set; } = 1000;
}
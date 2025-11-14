using System.Diagnostics;
using Kafka.Client.Statistics;
using KafkaFlow;
using Microsoft.Extensions.Logging;

namespace Kafka.Client.Middlewares;

public class StatsTracingMiddleware(ILogger<StatsTracingMiddleware> logger) : IMessageMiddleware
{
    private static readonly ProcessingStats Stats = new(1000);

    public async Task Invoke(IMessageContext context, MiddlewareDelegate next)
    {
        var stopwatch = Stopwatch.StartNew();
        await next(context);
        stopwatch.Stop();

        Stats.Add(stopwatch.ElapsedMilliseconds);

        var (avg, min, max, p95, p99, msgPerSec) = Stats.GetStats();

        logger.LogInformation(
            "Processing: {Elapsed}ms | Avg: {Avg}ms | Min: {Min}ms | Max: {Max}ms | 95th: {P95}ms | 99th: {P99}ms | Rate: {Rate}/sec",
            stopwatch.ElapsedMilliseconds, avg, min, max, p95, p99, msgPerSec);
    }
}
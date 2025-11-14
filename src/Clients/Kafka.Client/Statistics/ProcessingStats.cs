using System.Collections.Concurrent;
using System.Diagnostics;

namespace Kafka.Client.Statistics;

public class ProcessingStats(int windowSize = 1000)
{
    private readonly ConcurrentQueue<long> _durations = new();
    private long _totalMessages;
    private readonly long _startTimeTicks = Stopwatch.GetTimestamp();

    public void Add(long durationMs)
    {
        _durations.Enqueue(durationMs);
        Interlocked.Increment(ref _totalMessages);

        while (_durations.Count > windowSize && _durations.TryDequeue(out _)) { }
    }

    public (double avg, long min, long max, double p95, double p99, double msgPerSec) GetStats()
    {
        if (_durations.IsEmpty)
            return (0, 0, 0, 0, 0, 0);

        var arr = _durations.ToArray();
        Array.Sort(arr);

        var count = arr.Length;
        var avg = arr.Average();
        var min = arr.First();
        var max = arr.Last();

        var p95 = Percentile(arr, 95);
        var p99 = Percentile(arr, 99);

        // Messages per second (since start)
        var elapsedSeconds = (Stopwatch.GetTimestamp() - _startTimeTicks) / (double)Stopwatch.Frequency;
        var msgPerSec = _totalMessages / Math.Max(elapsedSeconds, 0.0001);

        return (avg, min, max, p95, p99, msgPerSec);
    }

    private static double Percentile(long[] sortedValues, double percentile)
    {
        if (sortedValues.Length == 0)
            return 0;

        var position = (percentile / 100.0) * (sortedValues.Length + 1);
        var index = (int)Math.Floor(position) - 1;

        if (index < 0) return sortedValues[0];
        if (index >= sortedValues.Length - 1) return sortedValues[^1];

        var fraction = position - Math.Floor(position);
        return sortedValues[index] + fraction * (sortedValues[index + 1] - sortedValues[index]);
    }
}
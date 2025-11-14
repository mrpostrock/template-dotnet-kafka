using Kafka.Client.Statistics;

namespace Kafka.Client.Tests;

[TestFixture]
    public class ProcessingStatsTests
    {
        [Test]
        public void Add_ShouldStoreValuesUpToWindowSize()
        {
            var stats = new ProcessingStats(5);

            for (var i = 1; i <= 10; i++)
                stats.Add(i);

            var (avg, _, _, _, _, _) = stats.GetStats();

            Assert.That(avg, Is.EqualTo(8).Within(0.1), "Avg should be computed only from last 5 values");
        }

        [Test]
        public void GetStats_ShouldReturnCorrectBasicMetrics()
        {
            var stats = new ProcessingStats(100);

            stats.Add(10);
            stats.Add(20);
            stats.Add(30);
            stats.Add(40);
            stats.Add(50);

            var (avg, min, max, p95, p99, _) = stats.GetStats();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(avg, Is.EqualTo(30));
            Assert.That(min, Is.EqualTo(10));
            Assert.That(max, Is.EqualTo(50));
            Assert.That(p95, Is.GreaterThanOrEqualTo(40).And.LessThanOrEqualTo(50));
            Assert.That(p99, Is.GreaterThanOrEqualTo(40).And.LessThanOrEqualTo(50));
        }
    }

        [Test]
        public void GetStats_ShouldHandleEmptyQueue()
        {
            var stats = new ProcessingStats();

            var (avg, min, max, p95, p99, msgPerSec) = stats.GetStats();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(avg, Is.Zero);
            Assert.That(min, Is.Zero);
            Assert.That(max, Is.Zero);
            Assert.That(p95, Is.Zero);
            Assert.That(p99, Is.Zero);
            Assert.That(msgPerSec, Is.Zero);
        }
    }

        [Test]
        public void GetStats_ShouldCalculatePercentilesCorrectly()
        {
            var stats = new ProcessingStats(100);

            // 1..100
            foreach (var i in Enumerable.Range(1, 100))
                stats.Add(i);

            var (_, _, _, p95, p99, _) = stats.GetStats();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(p95, Is.InRange(94, 96), "p95 should be around 95");
            Assert.That(p99, Is.InRange(98, 100), "p99 should be around 99");
        }
    }

        [Test]
        public void GetStats_ShouldCalculateMessageRate()
        {
            var stats = new ProcessingStats(100);

            stats.Add(10);
            stats.Add(15);
            stats.Add(20);

            // Подождем немного, чтобы прошла хотя бы 1 секунда
            Thread.Sleep(1000);

            stats.Add(25);
            stats.Add(30);

            var (_, _, _, _, _, rate) = stats.GetStats();

            Assert.That(rate, Is.GreaterThan(0));
            TestContext.Out.WriteLine($"Messages per second: {rate:F2}");
        }

        [Test]
        public void Percentiles_ShouldReturnCorrectValuesForSmallSets()
        {
            var stats = new ProcessingStats(10);

            stats.Add(100);
            stats.Add(200);

            var (_, _, _, p95, p99, _) = stats.GetStats();

        using (Assert.EnterMultipleScope())
        {
            // при 2 элементах p95 и p99 должны быть ближе к max
            Assert.That(p95, Is.GreaterThanOrEqualTo(150));
            Assert.That(p99, Is.GreaterThanOrEqualTo(190));
        }
    }
    }
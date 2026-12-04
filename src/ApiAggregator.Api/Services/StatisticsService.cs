using System.Collections.Concurrent;
using ApiAggregator.Api.Models;

namespace ApiAggregator.Api.Services;

/// <summary>
/// Thread-safe request statistics per external API. Registered as a singleton,
/// so all requests update the same counters at the same time.
/// </summary>
public class StatisticsService : IStatisticsService
{
    private const long FastThresholdMs = 100;
    private const long SlowThresholdMs = 200;

    private readonly ConcurrentDictionary<string, ApiCounters> _counters =
        new ConcurrentDictionary<string, ApiCounters>();

    public void RecordRequest(string apiName, long elapsedMilliseconds)
    {
        ApiCounters counters = _counters.GetOrAdd(apiName, _ => new ApiCounters());
        counters.Record(elapsedMilliseconds);
    }

    public List<ApiStatistics> GetStatistics()
    {
        return _counters
            .OrderBy(pair => pair.Key)
            .Select(pair => pair.Value.ToStatistics(pair.Key))
            .ToList();
    }

    // Counters for one API. Every field is updated with Interlocked, so many threads
    // can record at the same time without locks and without losing an update.
    private class ApiCounters
    {
        private long _totalRequests;
        private long _totalMilliseconds;
        private long _fast;
        private long _average;
        private long _slow;

        public void Record(long elapsedMilliseconds)
        {
            Interlocked.Increment(ref _totalRequests);
            Interlocked.Add(ref _totalMilliseconds, elapsedMilliseconds);
            IncrementBucket(elapsedMilliseconds);
        }

        public ApiStatistics ToStatistics(string apiName)
        {
            long totalRequests = Interlocked.Read(ref _totalRequests);
            long totalMilliseconds = Interlocked.Read(ref _totalMilliseconds);

            return new ApiStatistics
            {
                Api = apiName,
                TotalRequests = totalRequests,
                AverageResponseTimeMs = GetAverage(totalMilliseconds, totalRequests),
                Buckets = new PerformanceBuckets
                {
                    Fast = Interlocked.Read(ref _fast),
                    Average = Interlocked.Read(ref _average),
                    Slow = Interlocked.Read(ref _slow)
                }
            };
        }

        private void IncrementBucket(long elapsedMilliseconds)
        {
            switch (elapsedMilliseconds)
            {
                case < FastThresholdMs:
                    Interlocked.Increment(ref _fast);
                    break;
                case <= SlowThresholdMs:
                    Interlocked.Increment(ref _average);
                    break;
                default:
                    Interlocked.Increment(ref _slow);
                    break;
            }
        }

        private static double GetAverage(long totalMilliseconds, long totalRequests)
        {
            if (totalRequests == 0)
            {
                return 0;
            }

            return Math.Round((double)totalMilliseconds / totalRequests, 2);
        }
    }
}

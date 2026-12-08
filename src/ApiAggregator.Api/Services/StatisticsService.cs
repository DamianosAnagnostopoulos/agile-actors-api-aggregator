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

    // The dictionary is thread-safe, so many threads can record at the same time without locks and without losing an update.
    // Each API has its own ApiCounters instance, which is also thread-safe.
    // The dictionary is never cleared, so it will keep growing if new APIs are added over time. This is acceptable because the number of APIs is expected to be small and bounded.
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

    public double? GetRecentAverageResponseTime(string apiName, TimeSpan period)
    {
        if (!_counters.TryGetValue(apiName, out ApiCounters? counters))
        {
            return null;
        }

        return counters.GetRecentAverage(DateTimeOffset.UtcNow - period);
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

        // Recent requests with their time, used to spot slowdowns. A lock is needed here
        // because removing old entries and reading the rest must happen as one step.
        private readonly List<RequestSample> _recentRequests = new List<RequestSample>();
        private readonly object _recentRequestsLock = new object();

        public void Record(long elapsedMilliseconds)
        {
            Interlocked.Increment(ref _totalRequests);
            Interlocked.Add(ref _totalMilliseconds, elapsedMilliseconds);
            IncrementBucket(elapsedMilliseconds);

            lock (_recentRequestsLock)
            {
                _recentRequests.Add(new RequestSample(DateTimeOffset.UtcNow, elapsedMilliseconds));
            }
        }

        // Average of the requests made after "since", or null if there were none.
        // Older entries are removed, so the list only keeps the recent period.
        public double? GetRecentAverage(DateTimeOffset since)
        {
            // Remove old entries and compute the average of the remaining ones. This is done under a lock to ensure thread safety.
            // Only one thread at a time can enter, but the lock is held for a short time, so it should not cause contention.
            lock (_recentRequestsLock)
            {
                _recentRequests.RemoveAll(request => request.Time < since);

                if (_recentRequests.Count == 0)
                {
                    return null;
                }

                return Math.Round(_recentRequests.Average(request => request.ElapsedMilliseconds), 2);
            }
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

    private class RequestSample
    {
        public RequestSample(DateTimeOffset time, long elapsedMilliseconds)
        {
            Time = time;
            ElapsedMilliseconds = elapsedMilliseconds;
        }

        public DateTimeOffset Time { get; }
        public long ElapsedMilliseconds { get; }
    }
}

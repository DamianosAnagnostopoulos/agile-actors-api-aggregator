using ApiAggregator.Api.Models;
using ApiAggregator.Api.Services;

namespace ApiAggregator.Tests;

public class StatisticsServiceTests
{
    [Fact]
    public void GetStatistics_NoRequests_ReturnsEmptyList()
    {
        StatisticsService service = new StatisticsService();

        List<ApiStatistics> statistics = service.GetStatistics();

        Assert.Empty(statistics);
    }

    [Theory]
    [InlineData(50, 1, 0, 0)]
    [InlineData(99, 1, 0, 0)]
    [InlineData(100, 0, 1, 0)]
    [InlineData(200, 0, 1, 0)]
    [InlineData(201, 0, 0, 1)]
    public void RecordRequest_PutsRequestInCorrectBucket(long elapsedMs, long fast, long average, long slow)
    {
        StatisticsService service = new StatisticsService();

        service.RecordRequest("GitHub", elapsedMs);

        PerformanceBuckets buckets = service.GetStatistics().Single().Buckets;
        Assert.Equal(fast, buckets.Fast);
        Assert.Equal(average, buckets.Average);
        Assert.Equal(slow, buckets.Slow);
    }

    [Fact]
    public void RecordRequest_CalculatesAverageResponseTime()
    {
        StatisticsService service = new StatisticsService();

        service.RecordRequest("GitHub", 100);
        service.RecordRequest("GitHub", 200);
        service.RecordRequest("GitHub", 600);

        ApiStatistics statistics = service.GetStatistics().Single();
        Assert.Equal(3, statistics.TotalRequests);
        Assert.Equal(300, statistics.AverageResponseTimeMs);
    }

    [Fact]
    public void RecordRequest_KeepsSeparateStatisticsPerApi()
    {
        StatisticsService service = new StatisticsService();

        service.RecordRequest("GitHub", 50);
        service.RecordRequest("HackerNews", 150);
        service.RecordRequest("HackerNews", 250);

        List<ApiStatistics> statistics = service.GetStatistics();
        Assert.Equal(2, statistics.Count);
        Assert.Equal(1, statistics.Single(s => s.Api == "GitHub").TotalRequests);
        Assert.Equal(2, statistics.Single(s => s.Api == "HackerNews").TotalRequests);
    }

    [Fact]
    public void GetRecentAverageResponseTime_UnknownApi_ReturnsNull()
    {
        StatisticsService service = new StatisticsService();

        double? average = service.GetRecentAverageResponseTime("GitHub", TimeSpan.FromMinutes(5));

        Assert.Null(average);
    }

    [Fact]
    public void GetRecentAverageResponseTime_ReturnsAverageOfRecentRequests()
    {
        StatisticsService service = new StatisticsService();
        service.RecordRequest("GitHub", 100);
        service.RecordRequest("GitHub", 300);

        double? average = service.GetRecentAverageResponseTime("GitHub", TimeSpan.FromMinutes(5));

        Assert.Equal(200, average);
    }

    [Fact]
    public void RecordRequest_FromManyThreadsAtOnce_LosesNoUpdates()
    {
        StatisticsService service = new StatisticsService();
        const int requestCount = 10_000;

        // Many threads write to the same counters at the same time.
        Parallel.For(0, requestCount, i => service.RecordRequest("GitHub", i % 300));

        ApiStatistics statistics = service.GetStatistics().Single();
        Assert.Equal(requestCount, statistics.TotalRequests);
        Assert.Equal(requestCount, statistics.Buckets.Fast + statistics.Buckets.Average + statistics.Buckets.Slow);
    }
}

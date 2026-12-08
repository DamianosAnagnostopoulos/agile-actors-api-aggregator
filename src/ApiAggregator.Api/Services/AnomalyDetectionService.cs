using ApiAggregator.Api.Models;

namespace ApiAggregator.Api.Services;

/// <summary>
/// Runs in the background and logs a warning when an API's average response time
/// over the last 5 minutes is more than 50% slower than its overall average.
/// </summary>
public class AnomalyDetectionService : BackgroundService
{
    private static readonly TimeSpan CheckInterval = TimeSpan.FromMinutes(1);
    private static readonly TimeSpan RecentPeriod = TimeSpan.FromMinutes(5);

    // 1.5 means "50% slower than the overall average".
    private const double SlowdownFactor = 1.5;

    private readonly IStatisticsService _statisticsService;
    private readonly ILogger<AnomalyDetectionService> _logger;

    public AnomalyDetectionService(IStatisticsService statisticsService, ILogger<AnomalyDetectionService> logger)
    {
        _statisticsService = statisticsService;
        _logger = logger;
    }

    /// <summary>
    /// Returns true if the recent average is more than 50% slower than the overall average.
    /// Public static method so it can be unit tested without starting the background service.
    /// </summary>
    public static bool IsSlowdown(double recentAverage, double overallAverage)
    {
        return recentAverage > overallAverage * SlowdownFactor;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            await Task.Delay(CheckInterval, stoppingToken);
            CheckAllApis();
        }
    }

    private void CheckAllApis()
    {
        foreach (ApiStatistics api in _statisticsService.GetStatistics())
        {
            CheckApi(api);
        }
    }

    private void CheckApi(ApiStatistics api)
    {
        double? recentAverage = _statisticsService.GetRecentAverageResponseTime(api.Api, RecentPeriod);

        // No requests in the last 5 minutes, so nothing to compare.
        if (recentAverage == null)
        {
            return;
        }

        if (IsSlowdown(recentAverage.Value, api.AverageResponseTimeMs))
        {
            _logger.LogWarning(
                "Performance anomaly: {Api} averaged {RecentAverage} ms over the last {Minutes} minutes, "
                + "more than 50% slower than its overall average of {OverallAverage} ms",
                api.Api, recentAverage.Value, RecentPeriod.TotalMinutes, api.AverageResponseTimeMs);
        }
    }
}

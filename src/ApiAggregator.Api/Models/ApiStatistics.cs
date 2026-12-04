namespace ApiAggregator.Api.Models;

/// <summary>
/// Request statistics for one external API, returned by GET /api/stats.
/// </summary>
public class ApiStatistics
{
    public string Api { get; set; } = string.Empty;
    public long TotalRequests { get; set; }
    public double AverageResponseTimeMs { get; set; }
    public PerformanceBuckets Buckets { get; set; } = new PerformanceBuckets();
}

public class PerformanceBuckets
{
    // Under 100 ms
    public long Fast { get; set; }

    // 100 to 200 ms
    public long Average { get; set; }

    // Over 200 ms
    public long Slow { get; set; }
}

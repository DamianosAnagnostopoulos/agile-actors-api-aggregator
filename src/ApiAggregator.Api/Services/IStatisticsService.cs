using ApiAggregator.Api.Models;

namespace ApiAggregator.Api.Services;

public interface IStatisticsService
{
    void RecordRequest(string apiName, long elapsedMilliseconds);

    List<ApiStatistics> GetStatistics();

    // Average response time of the requests made during the last "period",
    // or null if there were no requests in that period.
    double? GetRecentAverageResponseTime(string apiName, TimeSpan period);
}

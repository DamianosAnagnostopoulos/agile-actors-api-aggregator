using ApiAggregator.Api.Models;

namespace ApiAggregator.Api.Services;

public interface IStatisticsService
{
    void RecordRequest(string apiName, long elapsedMilliseconds);

    List<ApiStatistics> GetStatistics();
}

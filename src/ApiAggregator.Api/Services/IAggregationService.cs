using ApiAggregator.Api.Models;

namespace ApiAggregator.Api.Services;

public interface IAggregationService
{
    Task<AggregatedResponse> GetAggregatedDataAsync(AggregationQuery query, CancellationToken cancellationToken);
}

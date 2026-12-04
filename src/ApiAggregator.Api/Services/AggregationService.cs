using ApiAggregator.Api.Clients;
using ApiAggregator.Api.Models;

namespace ApiAggregator.Api.Services;

public class AggregationService : IAggregationService
{
    private readonly IEnumerable<IExternalApiClient> _clients;
    private readonly ILogger<AggregationService> _logger;

    public AggregationService(IEnumerable<IExternalApiClient> clients, ILogger<AggregationService> logger)
    {
        _clients = clients;
        _logger = logger;
    }

    public async Task<AggregatedResponse> GetAggregatedDataAsync(CancellationToken cancellationToken)
    {
        // Start all calls first, then wait for all of them, so they run in parallel.
        List<Task<SourceResult>> tasks = _clients
            .Select(client => FetchFromSourceAsync(client, cancellationToken))
            .ToList();

        SourceResult[] results = await Task.WhenAll(tasks);

        return new AggregatedResponse
        {
            GeneratedAt = DateTimeOffset.UtcNow,
            Sources = results.Select(ToSourceStatus).ToList(),
            Items = results.SelectMany(result => result.Items).ToList()
        };
    }

    // Never throws for a failing source: it is reported as unavailable,
    // so the other sources still return their data.
    private async Task<SourceResult> FetchFromSourceAsync(IExternalApiClient client, CancellationToken cancellationToken)
    {
        try
        {
            List<AggregatedItem> items = await client.GetItemsAsync(cancellationToken);
            return Available(client.Name, items);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Source {Source} failed", client.Name);
            return Unavailable(client.Name, ex.Message);
        }
    }

    private static SourceResult Available(string source, List<AggregatedItem> items)
    {
        return new SourceResult
        {
            Source = source,
            IsAvailable = true,
            Items = items
        };
    }

    private static SourceResult Unavailable(string source, string error)
    {
        return new SourceResult
        {
            Source = source,
            IsAvailable = false,
            Error = error
        };
    }

    private static SourceStatus ToSourceStatus(SourceResult result)
    {
        return new SourceStatus
        {
            Source = result.Source,
            IsAvailable = result.IsAvailable,
            Error = result.Error,
            ItemCount = result.Items.Count
        };
    }
}

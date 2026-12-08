using System.Diagnostics;
using ApiAggregator.Api.Clients;
using ApiAggregator.Api.Models;
using Microsoft.Extensions.Caching.Memory;

namespace ApiAggregator.Api.Services;

public class AggregationService : IAggregationService
{
    private static readonly TimeSpan CacheDuration = TimeSpan.FromMinutes(5);

    private readonly IEnumerable<IExternalApiClient> _clients;
    private readonly IMemoryCache _cache;
    private readonly IStatisticsService _statistics;
    private readonly ILogger<AggregationService> _logger;

    public AggregationService(
        IEnumerable<IExternalApiClient> clients,
        IMemoryCache cache,
        IStatisticsService statistics,
        ILogger<AggregationService> logger)
    {
        _clients = clients;
        _cache = cache;
        _statistics = statistics;
        _logger = logger;
    }

    public async Task<AggregatedResponse> GetAggregatedDataAsync(AggregationQuery query, CancellationToken cancellationToken)
    {
        // Start all calls first, then wait for all of them, so they run in parallel.
        List<Task<SourceResult>> tasks = _clients
            .Select(client => FetchFromSourceAsync(client, cancellationToken))
            .ToList();

        // Wait for all tasks to complete, even if some fail. Each task returns a SourceResult indicating success or failure.
        SourceResult[] results = await Task.WhenAll(tasks);

        IEnumerable<AggregatedItem> allItems = results.SelectMany(result => result.Items);
        IEnumerable<AggregatedItem> filteredItems = FilterByCategory(allItems, query.Category);
        IEnumerable<AggregatedItem> sortedItems = Sort(filteredItems, query.SortBy, query.Order);

        return new AggregatedResponse
        {
            GeneratedAt = DateTimeOffset.UtcNow,
            Sources = results.Select(ToSourceStatus).ToList(),
            Items = sortedItems.ToList()
        };
    }

    private static IEnumerable<AggregatedItem> FilterByCategory(IEnumerable<AggregatedItem> items, string? category)
    {
        if (string.IsNullOrWhiteSpace(category))
        {
            return items;
        }

        return items.Where(item => string.Equals(item.Category, category, StringComparison.OrdinalIgnoreCase));
    }

    // Items without a value (e.g. weather has no score) always go last, whatever the order.
    // Two-level sort: first by "value is missing" (false sorts before true),
    // then by the value itself. Like SQL's ORDER BY (Score IS NULL), Score.
    private static IEnumerable<AggregatedItem> Sort(IEnumerable<AggregatedItem> items, SortBy sortBy, SortOrder order)
    {
        if (sortBy == SortBy.Relevance)
        {
            IOrderedEnumerable<AggregatedItem> scoredFirst = items.OrderBy(item => item.Score == null);

            return order == SortOrder.Asc
                ? scoredFirst.ThenBy(item => item.Score)
                : scoredFirst.ThenByDescending(item => item.Score);
        }

        IOrderedEnumerable<AggregatedItem> datedFirst = items.OrderBy(item => item.Date == null);

        return order == SortOrder.Asc
            ? datedFirst.ThenBy(item => item.Date)
            : datedFirst.ThenByDescending(item => item.Date);
    }

    // Never throws for a failing source: it is reported as unavailable,
    // so the other sources still return their data.
    private async Task<SourceResult> FetchFromSourceAsync(IExternalApiClient client, CancellationToken cancellationToken)
    {
        try
        {
            List<AggregatedItem> items = await GetItemsWithCacheAsync(client, cancellationToken);
            return Available(client.Name, items);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Source {Source} failed", client.Name);
            return Unavailable(client.Name, ex.Message);
        }
    }

    // Only successful results are cached. If a call fails, nothing is stored,
    // so the next request tries the source again instead of remembering the failure.
    private async Task<List<AggregatedItem>> GetItemsWithCacheAsync(IExternalApiClient client, CancellationToken cancellationToken)
    {
        string cacheKey = "items:" + client.Name;

        if (_cache.TryGetValue(cacheKey, out List<AggregatedItem>? cachedItems) && cachedItems != null)
        {
            return cachedItems;
        }

        List<AggregatedItem> items = await GetItemsAndMeasureAsync(client, cancellationToken);
        _cache.Set(cacheKey, items, CacheDuration);

        return items;
    }

    // Times every real call to the external API, successful or not.
    // Cache hits never get here, so they are not counted.
    private async Task<List<AggregatedItem>> GetItemsAndMeasureAsync(IExternalApiClient client, CancellationToken cancellationToken)
    {
        Stopwatch stopwatch = Stopwatch.StartNew();

        try
        {
            return await client.GetItemsAsync(cancellationToken);
        }
        finally
        {
            stopwatch.Stop();
            _statistics.RecordRequest(client.Name, stopwatch.ElapsedMilliseconds);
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

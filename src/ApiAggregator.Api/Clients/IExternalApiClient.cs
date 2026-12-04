using ApiAggregator.Api.Models;

namespace ApiAggregator.Api.Clients;

/// <summary>
/// One implementation per external API. To add a new source, implement this
/// interface and register it in Program.cs.
/// </summary>
public interface IExternalApiClient
{
    string Name { get; }

    Task<List<AggregatedItem>> GetItemsAsync(CancellationToken cancellationToken);
}

using ApiAggregator.Api.Clients;
using ApiAggregator.Api.Models;

namespace ApiAggregator.Tests.Fakes;

/// <summary>
/// Stand-in for a real external API client. Each test sets what it should return,
/// whether it should fail, and how long it should take.
/// </summary>
public class FakeApiClient : IExternalApiClient
{
    public FakeApiClient(string name)
    {
        Name = name;
    }

    public string Name { get; }

    public List<AggregatedItem> Items { get; set; } = new List<AggregatedItem>();

    // When set, the call fails with this exception instead of returning Items.
    public Exception? ExceptionToThrow { get; set; }

    public TimeSpan Delay { get; set; } = TimeSpan.Zero;

    // How many times the client was really called (useful to check caching).
    public int CallCount { get; private set; }

    public async Task<List<AggregatedItem>> GetItemsAsync(CancellationToken cancellationToken)
    {
        CallCount++;

        await Task.Delay(Delay, cancellationToken);

        if (ExceptionToThrow != null)
        {
            throw ExceptionToThrow;
        }

        return Items;
    }
}

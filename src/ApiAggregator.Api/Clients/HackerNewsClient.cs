using ApiAggregator.Api.Models;

namespace ApiAggregator.Api.Clients;

/// <summary>
/// A client for fetching data from the Hacker News API and mapping it to the common AggregatedItem shape.
/// Failures are not caught here: the exception goes up to AggregationService, which reports the source as unavailable and keeps the data from the other sources.
/// </summary>
public class HackerNewsClient : IExternalApiClient
{
    private readonly HttpClient _httpClient;

    public HackerNewsClient(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public string Name => "HackerNews";

    public async Task<List<AggregatedItem>> GetItemsAsync(CancellationToken cancellationToken)
    {
        // Fetch the front page of Hacker News and deserialize it into a HackerNewsResponse object.
        HackerNewsResponse? response =
            await _httpClient.GetFromJsonAsync<HackerNewsResponse>(ApiUrls.HackerNews.FrontPage, cancellationToken);

        if (response == null)
        {
            return new List<AggregatedItem>();
        }

        return response.Hits
            .Where(HasTitle)
            .Select(ToAggregatedItem) // Map HackerNewsHit to AggregatedItem
            .ToList();
    }

    private static bool HasTitle(HackerNewsHit hit)
    {
        return !string.IsNullOrWhiteSpace(hit.Title);
    }

    private AggregatedItem ToAggregatedItem(HackerNewsHit hit)
    {
        return new AggregatedItem
        {
            Source = Name,
            Category = "news",
            Title = hit.Title!,
            Url = GetUrl(hit),
            Date = hit.CreatedAt,
            Score = hit.Points
        };
    }

    // Text posts such as "Ask HN" have no external link, so point to the discussion page.
    private static string GetUrl(HackerNewsHit hit)
    {
        if (string.IsNullOrWhiteSpace(hit.Url))
        {
            return ApiUrls.HackerNews.ItemPage + hit.ObjectId;
        }

        return hit.Url;
    }
}

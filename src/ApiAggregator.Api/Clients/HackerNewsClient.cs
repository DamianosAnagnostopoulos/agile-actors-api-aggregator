using ApiAggregator.Api.Models;

namespace ApiAggregator.Api.Clients;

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
        HackerNewsResponse? response =
            await _httpClient.GetFromJsonAsync<HackerNewsResponse>(ApiUrls.HackerNews.FrontPage, cancellationToken);

        if (response == null)
        {
            return new List<AggregatedItem>();
        }

        return response.Hits
            .Where(HasTitle)
            .Select(ToAggregatedItem)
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

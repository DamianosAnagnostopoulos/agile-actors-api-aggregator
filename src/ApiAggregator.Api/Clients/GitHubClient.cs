using ApiAggregator.Api.Models;

namespace ApiAggregator.Api.Clients;

/// <summary>
/// A client for fetching data from the GitHub API and mapping it to the common AggregatedItem shape.
/// Failures are not caught here: the exception goes up to AggregationService, which reports the source as unavailable and keeps the data from the other sources.
/// </summary>
public class GitHubClient : IExternalApiClient
{
    private readonly HttpClient _httpClient;

    public GitHubClient(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public string Name => "GitHub";

    public async Task<List<AggregatedItem>> GetItemsAsync(CancellationToken cancellationToken)
    {
        GitHubResponse? response =
            await _httpClient.GetFromJsonAsync<GitHubResponse>(ApiUrls.GitHub.TopCSharpRepos, cancellationToken);

        if (response == null)
        {
            return new List<AggregatedItem>();
        }

        return response.Items
            .Where(HasName)
            .Select(ToAggregatedItem)
            .ToList();
    }

    private static bool HasName(GitHubRepository repository)
    {
        return !string.IsNullOrWhiteSpace(repository.FullName);
    }

    private AggregatedItem ToAggregatedItem(GitHubRepository repository)
    {
        return new AggregatedItem
        {
            Source = Name,
            Category = "code",
            Title = GetTitle(repository),
            Url = repository.HtmlUrl,
            Date = repository.PushedAt,
            Score = repository.StargazersCount
        };
    }

    // "owner/name: description", or just "owner/name" when there is no description.
    private static string GetTitle(GitHubRepository repository)
    {
        if (string.IsNullOrWhiteSpace(repository.Description))
        {
            return repository.FullName!;
        }

        return $"{repository.FullName}: {repository.Description}";
    }
}

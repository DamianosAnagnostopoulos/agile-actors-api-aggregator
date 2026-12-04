using System.Text.Json.Serialization;

namespace ApiAggregator.Api.Clients;

// Only the fields we use from https://api.github.com/search/repositories
public class GitHubResponse
{
    [JsonPropertyName("items")]
    public List<GitHubRepository> Items { get; set; } = new List<GitHubRepository>();
}

public class GitHubRepository
{
    // "owner/name", e.g. "dotnet/runtime"
    [JsonPropertyName("full_name")]
    public string? FullName { get; set; }

    [JsonPropertyName("description")]
    public string? Description { get; set; }

    [JsonPropertyName("html_url")]
    public string? HtmlUrl { get; set; }

    [JsonPropertyName("stargazers_count")]
    public int StargazersCount { get; set; }

    // Last push to any branch, a good sign of recent activity
    [JsonPropertyName("pushed_at")]
    public DateTimeOffset? PushedAt { get; set; }
}

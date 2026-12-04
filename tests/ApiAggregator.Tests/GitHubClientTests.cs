using System.Net;
using ApiAggregator.Api.Clients;
using ApiAggregator.Api.Models;
using ApiAggregator.Tests.Fakes;

namespace ApiAggregator.Tests;

public class GitHubClientTests
{
    [Fact]
    public async Task GetItems_MapsRepositoryToAggregatedItem()
    {
        string json = """
            { "items": [ {
                "full_name": "dotnet/runtime",
                "description": ".NET runtime",
                "html_url": "https://github.com/dotnet/runtime",
                "stargazers_count": 15000,
                "pushed_at": "2026-12-03T18:45:13Z"
            } ] }
            """;
        GitHubClient client = CreateClient(HttpStatusCode.OK, json);

        List<AggregatedItem> items = await client.GetItemsAsync(CancellationToken.None);

        AggregatedItem item = Assert.Single(items);
        Assert.Equal("GitHub", item.Source);
        Assert.Equal("code", item.Category);
        Assert.Equal("dotnet/runtime: .NET runtime", item.Title);
        Assert.Equal("https://github.com/dotnet/runtime", item.Url);
        Assert.Equal(15000, item.Score);
        Assert.Equal(new DateTimeOffset(2026, 12, 3, 18, 45, 13, TimeSpan.Zero), item.Date);
    }

    [Fact]
    public async Task GetItems_RepositoryWithoutDescription_UsesNameAsTitle()
    {
        string json = """
            { "items": [ { "full_name": "dotnet/runtime", "description": null } ] }
            """;
        GitHubClient client = CreateClient(HttpStatusCode.OK, json);

        List<AggregatedItem> items = await client.GetItemsAsync(CancellationToken.None);

        Assert.Equal("dotnet/runtime", Assert.Single(items).Title);
    }

    [Fact]
    public async Task GetItems_RepositoryWithoutName_IsSkipped()
    {
        string json = """
            { "items": [
                { "full_name": null },
                { "full_name": "dotnet/runtime" }
            ] }
            """;
        GitHubClient client = CreateClient(HttpStatusCode.OK, json);

        List<AggregatedItem> items = await client.GetItemsAsync(CancellationToken.None);

        Assert.Equal("dotnet/runtime", Assert.Single(items).Title);
    }

    [Fact]
    public async Task GetItems_RateLimited_Throws()
    {
        // GitHub answers 403 when the rate limit is exceeded.
        GitHubClient client = CreateClient(HttpStatusCode.Forbidden, "");

        await Assert.ThrowsAsync<HttpRequestException>(() => client.GetItemsAsync(CancellationToken.None));
    }

    private static GitHubClient CreateClient(HttpStatusCode statusCode, string json)
    {
        FakeHttpMessageHandler handler = new FakeHttpMessageHandler(statusCode, json);
        HttpClient httpClient = new HttpClient(handler)
        {
            BaseAddress = new Uri(ApiUrls.GitHub.BaseUrl)
        };

        return new GitHubClient(httpClient);
    }
}

using System.Net;
using ApiAggregator.Api.Clients;
using ApiAggregator.Api.Models;
using ApiAggregator.Tests.Fakes;

namespace ApiAggregator.Tests;

public class HackerNewsClientTests
{
    [Fact]
    public async Task GetItems_MapsStoryToAggregatedItem()
    {
        string json = """
            { "hits": [ {
                "objectID": "123",
                "title": "A new .NET release",
                "url": "https://example.com/dotnet",
                "points": 250,
                "created_at": "2026-12-03T17:32:51Z"
            } ] }
            """;
        HackerNewsClient client = CreateClient(HttpStatusCode.OK, json);

        List<AggregatedItem> items = await client.GetItemsAsync(CancellationToken.None);

        AggregatedItem item = Assert.Single(items);
        Assert.Equal("HackerNews", item.Source);
        Assert.Equal("news", item.Category);
        Assert.Equal("A new .NET release", item.Title);
        Assert.Equal("https://example.com/dotnet", item.Url);
        Assert.Equal(250, item.Score);
        Assert.Equal(new DateTimeOffset(2026, 12, 3, 17, 32, 51, TimeSpan.Zero), item.Date);
    }

    [Fact]
    public async Task GetItems_StoryWithoutUrl_LinksToDiscussionPage()
    {
        string json = """
            { "hits": [ { "objectID": "456", "title": "Ask HN: Favourite C# feature?", "url": null } ] }
            """;
        HackerNewsClient client = CreateClient(HttpStatusCode.OK, json);

        List<AggregatedItem> items = await client.GetItemsAsync(CancellationToken.None);

        Assert.Equal("https://news.ycombinator.com/item?id=456", Assert.Single(items).Url);
    }

    [Fact]
    public async Task GetItems_StoryWithoutTitle_IsSkipped()
    {
        string json = """
            { "hits": [
                { "objectID": "1", "title": "" },
                { "objectID": "2", "title": "Kept" }
            ] }
            """;
        HackerNewsClient client = CreateClient(HttpStatusCode.OK, json);

        List<AggregatedItem> items = await client.GetItemsAsync(CancellationToken.None);

        Assert.Equal("Kept", Assert.Single(items).Title);
    }

    [Fact]
    public async Task GetItems_ServerError_Throws()
    {
        // The client does not handle errors itself; AggregationService turns them into "unavailable".
        HackerNewsClient client = CreateClient(HttpStatusCode.InternalServerError, "");

        await Assert.ThrowsAsync<HttpRequestException>(() => client.GetItemsAsync(CancellationToken.None));
    }

    private static HackerNewsClient CreateClient(HttpStatusCode statusCode, string json)
    {
        FakeHttpMessageHandler handler = new FakeHttpMessageHandler(statusCode, json);
        HttpClient httpClient = new HttpClient(handler)
        {
            BaseAddress = new Uri(ApiUrls.HackerNews.BaseUrl)
        };

        return new HackerNewsClient(httpClient);
    }
}

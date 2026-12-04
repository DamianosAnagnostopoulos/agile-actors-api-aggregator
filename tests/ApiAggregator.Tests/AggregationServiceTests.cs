using System.Diagnostics;
using ApiAggregator.Api.Clients;
using ApiAggregator.Api.Models;
using ApiAggregator.Api.Services;
using ApiAggregator.Tests.Fakes;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging.Abstractions;

namespace ApiAggregator.Tests;

public class AggregationServiceTests
{
    // xUnit creates a new instance of this class for every test,
    // so each test gets an empty cache and empty statistics.
    private readonly MemoryCache _cache = new MemoryCache(new MemoryCacheOptions());
    private readonly StatisticsService _statistics = new StatisticsService();

    [Fact]
    public async Task GetAggregatedData_AllSourcesSucceed_ReturnsItemsFromAllSources()
    {
        FakeApiClient weather = new FakeApiClient("Weather") { Items = { CreateItem("Weather", "weather") } };
        FakeApiClient news = new FakeApiClient("News") { Items = { CreateItem("News", "news"), CreateItem("News", "news") } };
        AggregationService service = CreateService(weather, news);

        AggregatedResponse response = await service.GetAggregatedDataAsync(new AggregationQuery(), CancellationToken.None);

        Assert.Equal(3, response.Items.Count);
        Assert.All(response.Sources, source => Assert.True(source.IsAvailable));
    }

    [Fact]
    public async Task GetAggregatedData_OneSourceFails_OtherSourcesStillReturnData()
    {
        FakeApiClient news = new FakeApiClient("News") { Items = { CreateItem("News", "news") } };
        FakeApiClient github = new FakeApiClient("GitHub")
        {
            ExceptionToThrow = new HttpRequestException("503 Service Unavailable")
        };
        AggregationService service = CreateService(news, github);

        AggregatedResponse response = await service.GetAggregatedDataAsync(new AggregationQuery(), CancellationToken.None);

        Assert.Single(response.Items);
        SourceStatus githubStatus = response.Sources.Single(s => s.Source == "GitHub");
        Assert.False(githubStatus.IsAvailable);
        Assert.Equal("503 Service Unavailable", githubStatus.Error);
        Assert.True(response.Sources.Single(s => s.Source == "News").IsAvailable);
    }

    [Fact]
    public async Task GetAggregatedData_CallsSourcesInParallel()
    {
        // Three sources of 500 ms each: about 0.5 s in parallel, 1.5 s one after the other.
        TimeSpan delay = TimeSpan.FromMilliseconds(500);
        AggregationService service = CreateService(
            new FakeApiClient("A") { Delay = delay },
            new FakeApiClient("B") { Delay = delay },
            new FakeApiClient("C") { Delay = delay });

        Stopwatch stopwatch = Stopwatch.StartNew();
        await service.GetAggregatedDataAsync(new AggregationQuery(), CancellationToken.None);
        stopwatch.Stop();

        Assert.True(stopwatch.ElapsedMilliseconds < 1200, $"Took {stopwatch.ElapsedMilliseconds} ms");
    }

    [Fact]
    public async Task GetAggregatedData_FilterByCategory_IgnoresCase()
    {
        FakeApiClient client = new FakeApiClient("Mixed")
        {
            Items = { CreateItem("Mixed", "news"), CreateItem("Mixed", "code"), CreateItem("Mixed", "news") }
        };
        AggregationService service = CreateService(client);
        AggregationQuery query = new AggregationQuery { Category = "NEWS" };

        AggregatedResponse response = await service.GetAggregatedDataAsync(query, CancellationToken.None);

        Assert.Equal(2, response.Items.Count);
        Assert.All(response.Items, item => Assert.Equal("news", item.Category));
    }

    [Fact]
    public async Task GetAggregatedData_SortByRelevanceDescending_PutsItemsWithoutScoreLast()
    {
        FakeApiClient client = new FakeApiClient("Mixed")
        {
            Items =
            {
                CreateItem("Mixed", "weather", score: null),
                CreateItem("Mixed", "news", score: 10),
                CreateItem("Mixed", "code", score: 500)
            }
        };
        AggregationService service = CreateService(client);
        AggregationQuery query = new AggregationQuery { SortBy = SortBy.Relevance, Order = SortOrder.Desc };

        AggregatedResponse response = await service.GetAggregatedDataAsync(query, CancellationToken.None);

        List<double?> scores = response.Items.Select(item => item.Score).ToList();
        Assert.Equal(new List<double?> { 500, 10, null }, scores);
    }

    [Fact]
    public async Task GetAggregatedData_SortByDateAscending_ReturnsOldestFirst()
    {
        DateTimeOffset today = new DateTimeOffset(2026, 12, 4, 0, 0, 0, TimeSpan.Zero);
        FakeApiClient client = new FakeApiClient("Mixed")
        {
            Items =
            {
                CreateItem("Mixed", "news", date: today),
                CreateItem("Mixed", "news", date: today.AddDays(-2)),
                CreateItem("Mixed", "news", date: today.AddDays(-1))
            }
        };
        AggregationService service = CreateService(client);
        AggregationQuery query = new AggregationQuery { SortBy = SortBy.Date, Order = SortOrder.Asc };

        AggregatedResponse response = await service.GetAggregatedDataAsync(query, CancellationToken.None);

        List<DateTimeOffset?> dates = response.Items.Select(item => item.Date).ToList();
        Assert.Equal(new List<DateTimeOffset?> { today.AddDays(-2), today.AddDays(-1), today }, dates);
    }

    [Fact]
    public async Task GetAggregatedData_SecondCall_IsServedFromCache()
    {
        FakeApiClient client = new FakeApiClient("News") { Items = { CreateItem("News", "news") } };
        AggregationService service = CreateService(client);

        await service.GetAggregatedDataAsync(new AggregationQuery(), CancellationToken.None);
        AggregatedResponse second = await service.GetAggregatedDataAsync(new AggregationQuery(), CancellationToken.None);

        Assert.Equal(1, client.CallCount);
        Assert.Single(second.Items);
    }

    [Fact]
    public async Task GetAggregatedData_FailedCall_IsNotCached()
    {
        FakeApiClient client = new FakeApiClient("GitHub") { ExceptionToThrow = new HttpRequestException("timeout") };
        AggregationService service = CreateService(client);

        await service.GetAggregatedDataAsync(new AggregationQuery(), CancellationToken.None);
        await service.GetAggregatedDataAsync(new AggregationQuery(), CancellationToken.None);

        Assert.Equal(2, client.CallCount);
    }

    [Fact]
    public async Task GetAggregatedData_RecordsStatisticsOnlyForRealCalls()
    {
        FakeApiClient client = new FakeApiClient("News") { Items = { CreateItem("News", "news") } };
        AggregationService service = CreateService(client);

        await service.GetAggregatedDataAsync(new AggregationQuery(), CancellationToken.None);
        await service.GetAggregatedDataAsync(new AggregationQuery(), CancellationToken.None);

        Assert.Equal(1, _statistics.GetStatistics().Single().TotalRequests);
    }

    private AggregationService CreateService(params IExternalApiClient[] clients)
    {
        return new AggregationService(clients, _cache, _statistics, NullLogger<AggregationService>.Instance);
    }

    private static AggregatedItem CreateItem(string source, string category, double? score = null, DateTimeOffset? date = null)
    {
        return new AggregatedItem
        {
            Source = source,
            Category = category,
            Title = "Test item",
            Score = score,
            Date = date
        };
    }
}

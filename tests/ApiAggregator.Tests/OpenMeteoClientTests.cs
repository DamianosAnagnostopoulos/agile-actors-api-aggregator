using System.Globalization;
using System.Net;
using ApiAggregator.Api.Clients;
using ApiAggregator.Api.Models;
using ApiAggregator.Tests.Fakes;

namespace ApiAggregator.Tests;

public class OpenMeteoClientTests
{
    private const string CurrentWeatherJson = """
        {
            "utc_offset_seconds": 7200,
            "current": { "time": "2026-12-04T10:30", "temperature_2m": 11.2, "wind_speed_10m": 6.5 }
        }
        """;

    [Fact]
    public async Task GetItems_MapsCurrentWeatherToAggregatedItem()
    {
        OpenMeteoClient client = CreateClient(HttpStatusCode.OK, CurrentWeatherJson);

        List<AggregatedItem> items = await client.GetItemsAsync(CancellationToken.None);

        AggregatedItem item = Assert.Single(items);
        Assert.Equal("OpenMeteo", item.Source);
        Assert.Equal("weather", item.Category);
        Assert.Equal("Athens: 11.2°C, wind 6.5 km/h", item.Title);
        Assert.Null(item.Url);
        Assert.Null(item.Score);
        // Local time 10:30 with the +2 hours offset from the response
        Assert.Equal(new DateTimeOffset(2026, 12, 4, 10, 30, 0, TimeSpan.FromHours(2)), item.Date);
    }

    [Fact]
    public async Task GetItems_GreekCulture_StillUsesDotAsDecimalSeparator()
    {
        CultureInfo originalCulture = CultureInfo.CurrentCulture;
        CultureInfo.CurrentCulture = new CultureInfo("el-GR");

        try
        {
            OpenMeteoClient client = CreateClient(HttpStatusCode.OK, CurrentWeatherJson);

            List<AggregatedItem> items = await client.GetItemsAsync(CancellationToken.None);

            Assert.Equal("Athens: 11.2°C, wind 6.5 km/h", Assert.Single(items).Title);
        }
        finally
        {
            CultureInfo.CurrentCulture = originalCulture;
        }
    }

    [Fact]
    public async Task GetItems_ResponseWithoutCurrent_ReturnsEmptyList()
    {
        OpenMeteoClient client = CreateClient(HttpStatusCode.OK, """{ "utc_offset_seconds": 7200 }""");

        List<AggregatedItem> items = await client.GetItemsAsync(CancellationToken.None);

        Assert.Empty(items);
    }

    private static OpenMeteoClient CreateClient(HttpStatusCode statusCode, string json)
    {
        FakeHttpMessageHandler handler = new FakeHttpMessageHandler(statusCode, json);
        HttpClient httpClient = new HttpClient(handler)
        {
            BaseAddress = new Uri(ApiUrls.OpenMeteo.BaseUrl)
        };

        return new OpenMeteoClient(httpClient);
    }
}

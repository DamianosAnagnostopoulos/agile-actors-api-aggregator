using System.Globalization;
using ApiAggregator.Api.Models;

namespace ApiAggregator.Api.Clients;

public class OpenMeteoClient : IExternalApiClient
{
    private readonly HttpClient _httpClient;

    public OpenMeteoClient(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public string Name
    {
        get { return "OpenMeteo"; }
    }

    public async Task<List<AggregatedItem>> GetItemsAsync(CancellationToken cancellationToken)
    {
        OpenMeteoResponse? response =
            await _httpClient.GetFromJsonAsync<OpenMeteoResponse>(ApiUrls.OpenMeteo.CurrentWeather, cancellationToken);

        List<AggregatedItem> items = new List<AggregatedItem>();
        if (response == null || response.Current == null)
        {
            return items;
        }

        DateTime localTime = DateTime.ParseExact(response.Current.Time, "yyyy-MM-ddTHH:mm", CultureInfo.InvariantCulture);
        TimeSpan offset = TimeSpan.FromSeconds(response.UtcOffsetSeconds);

        items.Add(new AggregatedItem
        {
            Source = Name,
            Category = "weather",
            Title = $"Athens: {response.Current.Temperature}°C, wind {response.Current.WindSpeed} km/h",
            Date = new DateTimeOffset(localTime, offset)
        });

        return items;
    }
}

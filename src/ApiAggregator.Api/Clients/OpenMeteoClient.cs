using System.Globalization;
using ApiAggregator.Api.Models;

namespace ApiAggregator.Api.Clients;

/// <summary>
/// A client for fetching data from the Open-Meteo API and mapping it to the common AggregatedItem shape.
/// Failures are not caught here: the exception goes up to AggregationService, which reports the source as unavailable and keeps the data from the other sources.
/// </summary>
public class OpenMeteoClient : IExternalApiClient
{
    private readonly HttpClient _httpClient;

    public OpenMeteoClient(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public string Name => "OpenMeteo";

    public async Task<List<AggregatedItem>> GetItemsAsync(CancellationToken cancellationToken)
    {
        OpenMeteoResponse? response =
            await _httpClient.GetFromJsonAsync<OpenMeteoResponse>(ApiUrls.OpenMeteo.CurrentWeather, cancellationToken);

        if (response == null || response.Current == null)
        {
            return new List<AggregatedItem>();
        }

        return new List<AggregatedItem>
        {
            ToAggregatedItem(response.Current, response.UtcOffsetSeconds)
        };
    }

    private AggregatedItem ToAggregatedItem(OpenMeteoCurrent current, int utcOffsetSeconds)
    {
        return new AggregatedItem
        {
            Source = Name,
            Category = "weather",
            // Invariant culture, so the decimal separator is "." on every machine.
            Title = string.Format(CultureInfo.InvariantCulture,
                "Athens: {0}°C, wind {1} km/h", current.Temperature, current.WindSpeed),
            Date = GetDate(current.Time, utcOffsetSeconds)
        };
    }

    // Open-Meteo returns local time without an offset, and the offset as a separate field.
    private static DateTimeOffset GetDate(string localTime, int utcOffsetSeconds)
    {
        DateTime time = DateTime.ParseExact(localTime, "yyyy-MM-ddTHH:mm", CultureInfo.InvariantCulture);
        TimeSpan offset = TimeSpan.FromSeconds(utcOffsetSeconds);

        return new DateTimeOffset(time, offset);
    }
}

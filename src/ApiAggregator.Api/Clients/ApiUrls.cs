namespace ApiAggregator.Api.Clients;

/// <summary>
/// All external API addresses in one place.
/// </summary>
public static class ApiUrls
{
    public static class OpenMeteo
    {
        public const string BaseUrl = "https://api.open-meteo.com/";

        // Current weather for Athens
        public const string CurrentWeather =
            "v1/forecast?latitude=37.98&longitude=23.73"
            + "&current=temperature_2m,wind_speed_10m&timezone=Europe%2FAthens";
    }
}

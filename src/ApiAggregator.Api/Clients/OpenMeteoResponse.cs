using System.Text.Json.Serialization;

namespace ApiAggregator.Api.Clients;

// Only the fields we use from https://api.open-meteo.com/v1/forecast
public class OpenMeteoResponse
{
    [JsonPropertyName("utc_offset_seconds")]
    public int UtcOffsetSeconds { get; set; }

    [JsonPropertyName("current")]
    public OpenMeteoCurrent? Current { get; set; }
}

public class OpenMeteoCurrent
{
    // Local time without offset, e.g. "2026-12-04T10:30"
    [JsonPropertyName("time")]
    public string Time { get; set; } = string.Empty;

    [JsonPropertyName("temperature_2m")]
    public double Temperature { get; set; }

    [JsonPropertyName("wind_speed_10m")]
    public double WindSpeed { get; set; }
}

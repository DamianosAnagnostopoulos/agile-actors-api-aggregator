using System.Text.Json.Serialization;

namespace ApiAggregator.Api.Clients;

// Only the fields we use from https://hn.algolia.com/api/v1/search
public class HackerNewsResponse
{
    [JsonPropertyName("hits")]
    public List<HackerNewsHit> Hits { get; set; } = new List<HackerNewsHit>();
}

public class HackerNewsHit
{
    [JsonPropertyName("objectID")]
    public string ObjectId { get; set; } = string.Empty;

    [JsonPropertyName("title")]
    public string? Title { get; set; }

    // Empty for text posts such as "Ask HN"
    [JsonPropertyName("url")]
    public string? Url { get; set; }

    [JsonPropertyName("points")]
    public int? Points { get; set; }

    [JsonPropertyName("created_at")]
    public DateTimeOffset CreatedAt { get; set; }
}

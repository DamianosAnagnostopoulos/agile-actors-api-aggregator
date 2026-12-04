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

    public static class HackerNews
    {
        // Algolia's HN Search API returns full stories in one call,
        // unlike the official API which needs one call per story.
        public const string BaseUrl = "https://hn.algolia.com/";

        public const string FrontPage = "api/v1/search?tags=front_page&hitsPerPage=20";

        // Discussion page, used when a story has no external link
        public const string ItemPage = "https://news.ycombinator.com/item?id=";
    }

    public static class GitHub
    {
        public const string BaseUrl = "https://api.github.com/";

        // Most starred C# repositories
        public const string TopCSharpRepos =
            "search/repositories?q=language:csharp&sort=stars&order=desc&per_page=20";
    }
}

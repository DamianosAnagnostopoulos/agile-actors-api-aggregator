namespace ApiAggregator.Api.Models;

/// <summary>
/// Query string options for GET /api/aggregate,
/// e.g. ?category=news&amp;sortBy=relevance&amp;order=desc
/// </summary>
public class AggregationQuery
{
    // weather, news or code. Empty means all categories.
    public string? Category { get; set; }

    public SortBy SortBy { get; set; } = SortBy.Date;

    public SortOrder Order { get; set; } = SortOrder.Desc;
}

public enum SortBy
{
    Date,

    // By score: points on Hacker News, stars on GitHub
    Relevance
}

public enum SortOrder
{
    Asc,
    Desc
}

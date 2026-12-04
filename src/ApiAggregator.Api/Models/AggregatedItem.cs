namespace ApiAggregator.Api.Models;

/// <summary>
/// Common shape that every external source maps its own response into.
/// </summary>
public class AggregatedItem
{
    public string Source { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string? Url { get; set; }
    public DateTimeOffset? Date { get; set; }
    public double? Score { get; set; }
}

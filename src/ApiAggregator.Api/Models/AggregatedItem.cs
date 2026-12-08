namespace ApiAggregator.Api.Models;

/// <summary>
/// Common shape that every external source maps its own response into.
/// </summary>
public class AggregatedItem
{
    public string Source { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string? Url { get; set; } // Some sources don't have a URL, so this is nullable.
    public DateTimeOffset? Date { get; set; } // Some sources don't have a date, so this is nullable.
    public double? Score { get; set; } // Some sources don't have a score, so this is nullable. weather does not have a score, for example.
}

namespace ApiAggregator.Api.Models;

/// <summary>
/// Outcome of calling one source. A failed source is reported as unavailable
/// instead of failing the whole aggregated response.
/// </summary>
public class SourceResult
{
    public string Source { get; set; } = string.Empty;
    public bool IsAvailable { get; set; }
    public string? Error { get; set; }
    public List<AggregatedItem> Items { get; set; } = new List<AggregatedItem>();
}

namespace ApiAggregator.Api.Models;

public class SourceStatus
{
    public string Source { get; set; } = string.Empty;
    public bool IsAvailable { get; set; }
    public string? Error { get; set; }
    public int ItemCount { get; set; }
}

namespace ApiAggregator.Api.Models;

public class AggregatedResponse
{
    public DateTimeOffset GeneratedAt { get; set; }
    public List<SourceStatus> Sources { get; set; } = new List<SourceStatus>();
    public List<AggregatedItem> Items { get; set; } = new List<AggregatedItem>();
}

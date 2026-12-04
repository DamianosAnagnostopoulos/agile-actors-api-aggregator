using ApiAggregator.Api.Services;

namespace ApiAggregator.Tests;

public class AnomalyDetectionServiceTests
{
    [Theory]
    [InlineData(160, 100, true)]   // 60% slower
    [InlineData(150, 100, false)]  // exactly 50% slower is not "more than 50%"
    [InlineData(140, 100, false)]  // 40% slower
    [InlineData(80, 100, false)]   // faster than usual
    public void IsSlowdown_ComparesRecentAverageWithOverallAverage(double recent, double overall, bool expected)
    {
        bool result = AnomalyDetectionService.IsSlowdown(recent, overall);

        Assert.Equal(expected, result);
    }
}

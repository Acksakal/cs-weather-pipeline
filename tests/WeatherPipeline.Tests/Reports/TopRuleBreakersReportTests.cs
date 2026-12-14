using WeatherPipeline.Core.Models;
using WeatherPipeline.Core.Reports;

namespace WeatherPipeline.Tests.Reports;

public sealed class TopRuleBreakersReportTests
{
    private static readonly DateTimeOffset Start = new(2026, 1, 15, 12, 0, 0, TimeSpan.Zero);

    private static IEnumerable<Alert> Alerts(string ruleName, string stationId, int count) =>
        Enumerable.Range(0, count).Select(minute => new Alert(stationId, Start.AddMinutes(minute), ruleName, "Test."));

    [Fact]
    public void Create_KnownData_GivesTheTopStationPerRule() // FR-R4
    {
        Alert[] alerts =
        [
            .. Alerts("Wind", "ST-01", 1),
            .. Alerts("Wind", "ST-02", 3),
            .. Alerts("Heat", "ST-01", 2),
            .. Alerts("Heat", "ST-02", 1),
        ];

        Assert.Equal(
            [new TopRuleBreaker("Heat", "ST-01", 2), new TopRuleBreaker("Wind", "ST-02", 3)],
            TopRuleBreakersReport.Create(alerts));
    }

    [Fact]
    public void Create_Tie_GivesEveryTiedStation() // FR-R4
    {
        Alert[] alerts =
        [
            .. Alerts("Wind", "ST-03", 2),
            .. Alerts("Wind", "ST-02", 1),
            .. Alerts("Wind", "ST-01", 2),
        ];

        Assert.Equal(
            [new TopRuleBreaker("Wind", "ST-01", 2), new TopRuleBreaker("Wind", "ST-03", 2)],
            TopRuleBreakersReport.Create(alerts));
    }

    [Fact]
    public void Create_NoAlerts_IsEmpty() => Assert.Empty(TopRuleBreakersReport.Create([])); // FR-R7

    [Fact]
    public void Create_Null_Throws() =>
        Assert.Throws<ArgumentNullException>(() => TopRuleBreakersReport.Create(null!));
}

using WeatherPipeline.Core.IO;
using WeatherPipeline.Core.Models;
using WeatherPipeline.Core.Reports;
using WeatherPipeline.Core.Storage;

namespace WeatherPipeline.App.Menu;

/// <summary>Prints each report as a table. The reports themselves are made in Core.</summary>
internal sealed class ReportCommands(
    IStore<ReadingKey, Reading> readings,
    IStore<AlertKey, Alert> alerts,
    IReadOnlyList<FileImportResult> importResults)
{
    public void StationTemperatures() => Table.Write(
        ["Station", "Average °C", "Minimum °C", "Maximum °C"],
        StationTemperatureReport.Create(readings.GetAll()).Select(row => new[]
        {
            row.StationId, $"{row.AverageC:F1}", $"{row.MinimumC:F1}", $"{row.MaximumC:F1}",
        }));

    public void DailyTemperatures() => Table.Write(
        ["Station", "Day", "Highest °C", "Lowest °C"],
        DailyTemperatureReport.Create(readings.GetAll()).Select(row => new[]
        {
            row.StationId, $"{row.Day:yyyy-MM-dd}", $"{row.HighestC:F1}", $"{row.LowestC:F1}",
        }));

    public void WindiestReadings()
    {
        var count = Prompt.WholeNumber("How many", 10, 1, 1000);
        Table.Write(
            ["Station", "Time", "Wind m/s"],
            WindiestReadingsReport.Create(readings.GetAll(), count).Select(reading => new[]
            {
                reading.StationId, $"{reading.Timestamp:u}", $"{reading.WindSpeedMs:F1}",
            }));
    }

    public void TopRuleBreakers() => Table.Write(
        ["Rule", "Station", "Alerts"],
        TopRuleBreakersReport.Create(alerts.GetAll()).Select(row => new[]
        {
            row.RuleName, row.StationId, $"{row.AlertCount:N0}",
        }));

    public void RejectedLines() => Table.Write(
        ["File", "Problem", "Lines"],
        RejectedLinesReport.Create(importResults).Select(row => new[]
        {
            Path.GetFileName(row.FilePath), $"{row.Kind}", $"{row.Count:N0}",
        }));

    public void HourlyReadings() => Table.Write(
        ["Station", "Hour (UTC)", "Readings"],
        HourlyReadingsReport.Create(readings.GetAll()).Select(row => new[]
        {
            row.StationId, $"{row.Hour:00}:00", $"{row.Count:N0}",
        }));
}

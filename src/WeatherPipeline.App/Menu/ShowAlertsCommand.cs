using WeatherPipeline.Core.Models;
using WeatherPipeline.Core.Storage;

namespace WeatherPipeline.App.Menu;

/// <summary>Prints how many alerts there are per rule, then the latest ones.</summary>
internal sealed class ShowAlertsCommand(IStore<AlertKey, Alert> alerts)
{
    public void Run()
    {
        var all = alerts.GetAll();
        if (all.Count == 0)
        {
            Console.WriteLine("There are no alerts.");
            return;
        }

        Table.Write(
            ["Rule", "Alerts"],
            all.CountBy(alert => alert.RuleName)
                .OrderBy(rule => rule.Key, StringComparer.Ordinal)
                .Select(rule => new[] { rule.Key, $"{rule.Value:N0}" }));

        Console.WriteLine();
        var count = Prompt.WholeNumber("How many of the latest alerts to list", 20, 1, 1000);
        Table.Write(
            ["Time", "Station", "Reason"],
            all.OrderByDescending(alert => alert.Timestamp)
                .ThenBy(alert => alert.StationId, StringComparer.Ordinal)
                .ThenBy(alert => alert.RuleName, StringComparer.Ordinal)
                .Take(count)
                .Select(alert => new[] { $"{alert.Timestamp:u}", alert.StationId, alert.Reason }));
    }
}

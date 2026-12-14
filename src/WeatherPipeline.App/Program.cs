using System.Globalization;
using System.Text;
using WeatherPipeline.App.Menu;
using WeatherPipeline.Core.Alerts;
using WeatherPipeline.Core.IO;
using WeatherPipeline.Core.Models;
using WeatherPipeline.Core.Storage;

// "." is the decimal separator everywhere, as in the input files.
CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
Console.OutputEncoding = Encoding.UTF8; // for the degree sign

// 1. Create the objects.
var stations = new InMemoryStore<string, Station>(station => station.Id);
var readings = new InMemoryStore<ReadingKey, Reading>(reading => reading.Key);
var alerts = new InMemoryStore<AlertKey, Alert>(alert => alert.Key);
var importResults = new List<FileImportResult>();
var silence = TimeSpan.FromMinutes(10);
var publisher = new PipelinePublisher(
    silence, [AlertRules.TemperatureAbove(25), AlertRules.WindAbove(15), AlertRules.SilentLongerThan(silence)]);

// 2. Connect the events.
publisher.ReadingAccepted += (_, e) => stations.TryAdd(new Station(e.Reading.StationId));
publisher.ReadingAccepted += (_, e) => readings.TryAdd(e.Reading);
publisher.AlertRaised += (_, e) => alerts.TryAdd(e.Alert);

// 3. Start the menu.
var reports = new ReportCommands(readings, alerts, importResults);
var reportMenu = new ConsoleMenu("Reports", "Back",
[
    new("Temperature per station", reports.StationTemperatures),
    new("Highest and lowest temperature per day", reports.DailyTemperatures),
    new("Windiest readings", reports.WindiestReadings),
    new("Stations that broke each rule most often", reports.TopRuleBreakers),
    new("Rejected lines per file", reports.RejectedLines),
    new("Readings per hour of the day", reports.HourlyReadings),
]);
var mainMenu = new ConsoleMenu("Weather Station Data Pipeline", "Exit",
[
    new("Generate sample data", new GenerateCommand().Run),
    new("Import station files", new ImportCommand(publisher, readings, importResults).Run),
    new("Show reports", reportMenu.Run),
    new("Show alerts", new ShowAlertsCommand(alerts).Run),
    new("Save archive", new SaveArchiveCommand(readings, stations).Run),
    new("Load archive", new LoadArchiveCommand(publisher, readings).Run),
]);
try
{
    mainMenu.Run();
}
catch (InputClosedException)
{
    // Nobody can type any more, so the app ends as if "Exit" had been chosen.
}

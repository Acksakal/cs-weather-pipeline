using WeatherPipeline.Core.Alerts;
using WeatherPipeline.Core.IO;
using WeatherPipeline.Core.Models;
using WeatherPipeline.Core.Parsing;
using WeatherPipeline.Core.Storage;

namespace WeatherPipeline.Tests.Alerts;

public sealed class PipelinePublisherTests : IDisposable
{
    private static readonly DateTimeOffset Start = new(2026, 1, 15, 12, 0, 0, TimeSpan.Zero);
    private static readonly TimeSpan FiveMinutes = TimeSpan.FromMinutes(5);

    private readonly TempDirectory _directory = new();

    public void Dispose() => _directory.Dispose();

    private static Reading At(int minute, double temperature = 20, double wind = 5, string station = "ST-01") =>
        new(station, Start.AddMinutes(minute), temperature, 50, 1013, wind);

    private static PipelinePublisher Create(params AlertRule[] rules) => new(FiveMinutes, rules);

    // ---- FR-E1: each happening is announced ----

    [Fact]
    public void Accept_RaisesReadingAccepted() // FR-E1
    {
        var publisher = Create();
        var received = new List<Reading>();
        publisher.ReadingAccepted += (sender, e) =>
        {
            Assert.Same(publisher, sender);
            received.Add(e.Reading);
        };
        var reading = At(0);

        publisher.Accept(reading);

        Assert.Equal([reading], received);
    }

    [Fact]
    public void Reject_RaisesLineRejected() // FR-E1
    {
        var publisher = Create();
        var received = new List<Rejection>();
        publisher.LineRejected += (_, e) => received.Add(e.Rejection);
        var rejection = new Rejection(7, ProblemKind.EmptyLine, "", "The line is empty.");

        publisher.Reject(rejection);

        Assert.Equal([rejection], received);
    }

    [Fact]
    public void Accept_GapLongerThanThreshold_RaisesStationSilent() // FR-E1
    {
        var publisher = Create();
        var received = new List<StationSilentEventArgs>();
        publisher.StationSilent += (_, e) => received.Add(e);

        publisher.Accept(At(0));
        publisher.Accept(At(1));
        publisher.Accept(At(6));  // gap of 5 minutes: equal, not longer
        publisher.Accept(At(20)); // gap of 14 minutes

        var silent = Assert.Single(received);
        Assert.Equal("ST-01", silent.StationId);
        Assert.Equal(Start.AddMinutes(6), silent.LastSeen);
        Assert.Equal(Start.AddMinutes(20), silent.ResumedAt);
        Assert.Equal(TimeSpan.FromMinutes(14), silent.Gap);
    }

    [Fact]
    public void Accept_SilenceIsTrackedPerStation()
    {
        var publisher = Create();
        var received = new List<string>();
        publisher.StationSilent += (_, e) => received.Add(e.StationId);

        publisher.Accept(At(0, station: "A"));
        publisher.Accept(At(0, station: "B"));
        publisher.Accept(At(4, station: "A"));
        publisher.Accept(At(8, station: "A"));
        publisher.Accept(At(8, station: "B")); // B's previous reading is from minute 0

        Assert.Equal(["B"], received);
    }

    [Fact]
    public void Accept_BrokenRule_RaisesAlertRaised() // FR-E1, FR-E3
    {
        var publisher = Create(AlertRules.TemperatureAbove(30));
        var received = new List<Alert>();
        publisher.AlertRaised += (_, e) => received.Add(e.Alert);

        publisher.Accept(At(0, temperature: 25));
        publisher.Accept(At(1, temperature: 35));

        var alert = Assert.Single(received);
        Assert.Equal(new AlertKey("ST-01", Start.AddMinutes(1), "TemperatureAbove(30)"), alert.Key);
    }

    [Fact]
    public void Accept_SeveralRulesBroken_OneAlertEachInRuleOrder()
    {
        var publisher = Create(
            AlertRules.TemperatureAbove(30),
            AlertRules.WindAbove(15),
            AlertRules.SilentLongerThan(FiveMinutes));
        var received = new List<string>();
        publisher.AlertRaised += (_, e) => received.Add(e.Alert.RuleName);

        publisher.Accept(At(0));
        publisher.Accept(At(30, temperature: 40, wind: 20));

        Assert.Equal(["TemperatureAbove(30)", "WindAbove(15)", "SilentLongerThan(00:05:00)"], received);
    }

    [Fact]
    public void Accept_EventsComeInDocumentedOrder()
    {
        var publisher = Create(AlertRules.TemperatureAbove(30));
        var order = new List<string>();
        publisher.ReadingAccepted += (_, _) => order.Add("accepted");
        publisher.StationSilent += (_, _) => order.Add("silent");
        publisher.AlertRaised += (_, _) => order.Add("alert");

        publisher.Accept(At(0));
        publisher.Accept(At(10, temperature: 40));

        Assert.Equal(["accepted", "accepted", "silent", "alert"], order);
    }

    [Fact]
    public void Events_WithoutSubscribers_DoNothing()
    {
        var publisher = Create(AlertRules.TemperatureAbove(30));

        publisher.Accept(At(0, temperature: 40));
        publisher.Accept(At(60, temperature: 40));
        publisher.Reject(new Rejection(2, ProblemKind.EmptyLine, "", "The line is empty."));
    }

    // ---- FR-E2: subscribe and unsubscribe at run time ----

    [Fact]
    public void Unsubscribe_HandlerReceivesNothingMore() // FR-E2
    {
        var publisher = Create();
        var count = 0;
        EventHandler<ReadingAcceptedEventArgs> handler = (_, _) => count++;

        publisher.ReadingAccepted += handler;
        publisher.Accept(At(0));
        publisher.ReadingAccepted -= handler;
        publisher.Accept(At(1));
        publisher.Accept(At(2));

        Assert.Equal(1, count);
    }

    [Fact]
    public void ManyHandlers_EachReceivesEveryEvent_AndUnsubscribingOneLeavesTheOthers() // FR-E2
    {
        var publisher = Create();
        var counts = new int[3];
        EventHandler<LineRejectedEventArgs>[] handlers =
        [
            (_, _) => counts[0]++,
            (_, _) => counts[1]++,
            (_, _) => counts[2]++,
        ];
        foreach (var handler in handlers)
        {
            publisher.LineRejected += handler;
        }
        var rejection = new Rejection(2, ProblemKind.EmptyLine, "", "The line is empty.");

        publisher.Reject(rejection);
        publisher.LineRejected -= handlers[1];
        publisher.Reject(rejection);

        Assert.Equal([2, 1, 2], counts);
    }

    [Fact]
    public void Unsubscribe_FromInsideTheHandler_Works() // FR-E2
    {
        var publisher = Create();
        var count = 0;
        EventHandler<ReadingAcceptedEventArgs>? handler = null;
        handler = (_, _) =>
        {
            count++;
            publisher.ReadingAccepted -= handler;
        };
        publisher.ReadingAccepted += handler;

        publisher.Accept(At(0));
        publisher.Accept(At(1));

        Assert.Equal(1, count);
    }

    [Fact]
    public void Unsubscribe_EveryEventType_ReceivesNothingMore() // FR-E2
    {
        var publisher = Create(AlertRules.TemperatureAbove(30));
        var received = 0;
        EventHandler<ReadingAcceptedEventArgs> onAccepted = (_, _) => received++;
        EventHandler<LineRejectedEventArgs> onRejected = (_, _) => received++;
        EventHandler<StationSilentEventArgs> onSilent = (_, _) => received++;
        EventHandler<AlertRaisedEventArgs> onAlert = (_, _) => received++;
        publisher.ReadingAccepted += onAccepted;
        publisher.LineRejected += onRejected;
        publisher.StationSilent += onSilent;
        publisher.AlertRaised += onAlert;
        publisher.Accept(At(0));

        publisher.ReadingAccepted -= onAccepted;
        publisher.LineRejected -= onRejected;
        publisher.StationSilent -= onSilent;
        publisher.AlertRaised -= onAlert;
        publisher.Accept(At(60, temperature: 40));
        publisher.Reject(new Rejection(2, ProblemKind.EmptyLine, "", "The line is empty."));

        Assert.Equal(1, received);
    }

    // ---- FR-E3: rules come from outside ----

    [Fact]
    public void FourthRule_DefinedHere_WorksWithoutChangingThePublisher() // FR-E3
    {
        // A rule the publisher has never heard of, written as a lambda in the test.
        var humid = new AlertRule("HumidityAbove(90)", context =>
            context.Current.HumidityPct > 90 ? $"Humidity {context.Current.HumidityPct} % is above 90 %." : null);
        var publisher = Create(
            AlertRules.TemperatureAbove(30),
            AlertRules.WindAbove(15),
            AlertRules.SilentLongerThan(FiveMinutes),
            humid);
        var received = new List<Alert>();
        publisher.AlertRaised += (_, e) => received.Add(e.Alert);

        publisher.Accept(new Reading("ST-01", Start, 20, 95, 1013, 5));

        var alert = Assert.Single(received);
        Assert.Equal("HumidityAbove(90)", alert.RuleName);
        Assert.Equal("Humidity 95 % is above 90 %.", alert.Reason);
        Assert.Equal(4, publisher.Rules.Count);
    }

    [Fact]
    public void Rule_SeesTheStationsPreviousReading()
    {
        // A rule that needs history: a temperature jump of more than 5 °C between readings.
        var jump = new AlertRule("TemperatureJump(5)", context =>
            context.Previous is { } previous && Math.Abs(context.Current.TemperatureC - previous.TemperatureC) > 5
                ? "Temperature jumped."
                : null);
        var publisher = Create(jump);
        var received = new List<DateTimeOffset>();
        publisher.AlertRaised += (_, e) => received.Add(e.Alert.Timestamp);

        publisher.Accept(At(0, temperature: 10));
        publisher.Accept(At(1, temperature: 14));
        publisher.Accept(At(2, temperature: 21));
        publisher.Accept(At(3, temperature: 20));

        Assert.Equal([Start.AddMinutes(2)], received);
    }

    // ---- Handlers that throw ----

    [Fact]
    public void HandlerThrows_ExceptionIsNotHidden_AndStateStaysCorrect()
    {
        var publisher = Create();
        var silences = 0;
        publisher.StationSilent += (_, _) => silences++;
        EventHandler<ReadingAcceptedEventArgs> broken = (_, _) => throw new InvalidOperationException("bug");
        publisher.ReadingAccepted += broken;

        Assert.Throws<InvalidOperationException>(() => publisher.Accept(At(0)));

        // The reading was still recorded as the station's last one, so the next gap is measured from it.
        publisher.ReadingAccepted -= broken;
        publisher.Accept(At(10));
        Assert.Equal(1, silences);
    }

    // ---- Constructor ----

    [Fact]
    public void Constructor_DuplicateRuleName_Throws()
    {
        Assert.Throws<ArgumentException>(() => Create(AlertRules.TemperatureAbove(30), AlertRules.TemperatureAbove(30)));
    }

    [Fact]
    public void Constructor_SameKindDifferentLimits_IsAllowed()
    {
        var publisher = Create(AlertRules.TemperatureAbove(30), AlertRules.TemperatureAbove(35));

        Assert.Equal(2, publisher.Rules.Count);
    }

    [Fact]
    public void Constructor_NullRule_Throws()
    {
        Assert.Throws<ArgumentException>(() => Create(AlertRules.TemperatureAbove(30), null!));
    }

    [Fact]
    public void Constructor_NullRules_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => new PipelinePublisher(FiveMinutes, null!));
    }

    [Fact]
    public void Constructor_ThresholdNotPositive_Throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new PipelinePublisher(TimeSpan.Zero, []));
    }

    [Fact]
    public void Constructor_RulesAreCopied()
    {
        var rules = new List<AlertRule> { AlertRules.TemperatureAbove(30) };
        var publisher = new PipelinePublisher(FiveMinutes, rules);

        rules.Add(AlertRules.WindAbove(15));

        Assert.Single(publisher.Rules);
    }

    [Fact]
    public void Accept_Null_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => Create().Accept(null!));
        Assert.Throws<ArgumentNullException>(() => Create().Reject(null!));
    }

    // ---- Wired to the importer and storage ----

    [Fact]
    public void WiredToImporter_EventsMatchTheSummary_AndAlertsAreStored()
    {
        var path = _directory.WriteLines(
            "a.csv",
            StationFileFormat.Header,
            "A,2026-01-15T12:00:00Z,20,50,1013,5",
            "A,2026-01-15T12:01:00Z,abc,50,1013,5",  // rejected
            "A,2026-01-15T12:02:00Z,31,50,1013,5",   // too hot
            "",                                      // rejected
            "A,2026-01-15T12:30:00Z,20,50,1013,25",  // silent for 28 minutes, too windy
            "A,2026-01-15T12:31:00Z,20,50,1013,5");
        var publisher = Create(
            AlertRules.TemperatureAbove(30),
            AlertRules.WindAbove(15),
            AlertRules.SilentLongerThan(TimeSpan.FromMinutes(10)));
        var readings = new InMemoryStore<ReadingKey, Reading>(reading => reading.Key);
        var alerts = new InMemoryStore<AlertKey, Alert>(alert => alert.Key);
        var rejected = 0;
        var silences = 0;
        publisher.ReadingAccepted += (_, e) => readings.TryAdd(e.Reading);
        publisher.AlertRaised += (_, e) => alerts.TryAdd(e.Alert);
        publisher.LineRejected += (_, _) => rejected++;
        publisher.StationSilent += (_, _) => silences++;

        var result = Assert.Single(new StationFileImporter(publisher.Accept, publisher.Reject).Import([path]));

        Assert.Equal(result.Accepted, readings.Count);
        Assert.Equal(result.Rejected, rejected);
        Assert.Equal(1, silences);
        Assert.Equal(
            ["SilentLongerThan(00:10:00)", "TemperatureAbove(30)", "WindAbove(15)"],
            alerts.GetAll().Select(alert => alert.RuleName).Order());
    }

    // ---- several threads at once ----

    [Fact]
    public void Accept_OneStationPerThread_EveryCountIsExact()
    {
        var limit = TimeSpan.FromMinutes(5);
        var publisher = new PipelinePublisher(limit, [AlertRules.SilentLongerThan(limit)]);
        int accepted = 0, silent = 0, alerts = 0;
        publisher.ReadingAccepted += (_, _) => Interlocked.Increment(ref accepted);
        publisher.StationSilent += (_, _) => Interlocked.Increment(ref silent);
        publisher.AlertRaised += (_, _) => Interlocked.Increment(ref alerts);
        var start = new DateTimeOffset(2026, 1, 15, 12, 0, 0, TimeSpan.Zero);

        ManyThreads.Run(8, thread =>
        {
            for (var i = 0; i < 1_000; i++)
            {
                // Pairs one minute apart, with ten minutes between the pairs: 499 silences.
                var time = start.AddMinutes(i / 2 * 11 + i % 2);
                publisher.Accept(new Reading($"S{thread}", time, 20, 50, 1013, 5));
            }
        });

        Assert.Equal(8 * 1_000, accepted);
        Assert.Equal(8 * 499, silent);
        Assert.Equal(8 * 499, alerts);
    }
}

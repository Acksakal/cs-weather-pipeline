using WeatherPipeline.Core.Models;
using WeatherPipeline.Core.Parsing;

namespace WeatherPipeline.Core.Alerts;

/// <summary>
/// Announces what happens during an import. Give <see cref="Accept"/> and <see cref="Reject"/> to
/// the importer as its delegates; anyone interested subscribes to the events.
/// </summary>
/// <remarks>
/// The publisher knows no rule by name: rules come in through the constructor, so a new rule needs
/// no change here (FR-E3). Safe to use from several threads at once. The handlers then also run on
/// those threads, at the same time, so they must be thread-safe. All readings of one station should
/// come from one thread, in time order; otherwise gaps between them mean nothing.
/// </remarks>
public sealed class PipelinePublisher
{
    private readonly IReadOnlyList<AlertRule> _rules;
    private readonly TimeSpan _silenceThreshold;

    // Only the latest reading of each station is kept, so memory grows with the number of
    // stations, not with the number of readings.
    private readonly Dictionary<string, Reading> _lastReadings = [];

    // Held only while the dictionary is used. Rules and handlers run outside it, so a slow handler
    // does not make other threads wait.
    private readonly Lock _lock = new();

    /// <param name="silenceThreshold">
    /// A gap between two readings of one station longer than this raises <see cref="StationSilent"/>.
    /// </param>
    /// <param name="rules">Checked against every accepted reading, in this order.</param>
    /// <exception cref="ArgumentException">Two rules have the same name.</exception>
    public PipelinePublisher(TimeSpan silenceThreshold, IEnumerable<AlertRule> rules)
    {
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(silenceThreshold, TimeSpan.Zero);
        ArgumentNullException.ThrowIfNull(rules);

        var list = rules.ToList();
        if (list.Any(rule => rule is null))
        {
            throw new ArgumentException("A rule cannot be null.", nameof(rules));
        }
        // The rule name is part of an alert's key, so two rules with one name would collide.
        var duplicate = list.GroupBy(rule => rule.Name).FirstOrDefault(group => group.Count() > 1);
        if (duplicate is not null)
        {
            throw new ArgumentException($"Two rules are named '{duplicate.Key}'.", nameof(rules));
        }

        _silenceThreshold = silenceThreshold;
        _rules = list;
    }

    /// <summary>A line became a reading.</summary>
    public event EventHandler<ReadingAcceptedEventArgs>? ReadingAccepted;

    /// <summary>A line was rejected.</summary>
    public event EventHandler<LineRejectedEventArgs>? LineRejected;

    /// <summary>A station's reading came more than the silence threshold after its previous one.</summary>
    public event EventHandler<StationSilentEventArgs>? StationSilent;

    /// <summary>A reading broke a rule. Raised once per broken rule.</summary>
    public event EventHandler<AlertRaisedEventArgs>? AlertRaised;

    public IReadOnlyList<AlertRule> Rules => _rules;

    public TimeSpan SilenceThreshold => _silenceThreshold;

    /// <summary>
    /// Announces the reading, then a silence if there was one, then one alert per broken rule.
    /// </summary>
    /// <remarks>
    /// An exception from a handler or a rule is not caught: it is a bug, and the import stops so
    /// that it is seen. The station's last reading is updated first, so the publisher's own state
    /// is still correct afterwards.
    /// </remarks>
    public void Accept(Reading reading)
    {
        ArgumentNullException.ThrowIfNull(reading);

        Reading? previous;
        lock (_lock)
        {
            _lastReadings.TryGetValue(reading.StationId, out previous);
            _lastReadings[reading.StationId] = reading;
        }
        var context = new RuleContext(reading, previous);

        // "?.Invoke" reads the field once, so a handler that unsubscribes in the meantime cannot
        // cause a NullReferenceException.
        ReadingAccepted?.Invoke(this, new ReadingAcceptedEventArgs(reading));

        if (context.Gap > _silenceThreshold)
        {
            StationSilent?.Invoke(this, new StationSilentEventArgs(reading.StationId, previous!.Timestamp, reading.Timestamp));
        }

        foreach (var rule in _rules)
        {
            if (rule.Evaluate(context) is { } alert)
            {
                AlertRaised?.Invoke(this, new AlertRaisedEventArgs(alert));
            }
        }
    }

    /// <summary>Announces a rejected line.</summary>
    public void Reject(Rejection rejection)
    {
        ArgumentNullException.ThrowIfNull(rejection);
        LineRejected?.Invoke(this, new LineRejectedEventArgs(rejection));
    }
}

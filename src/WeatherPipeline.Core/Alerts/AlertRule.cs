using WeatherPipeline.Core.Models;

namespace WeatherPipeline.Core.Alerts;

/// <summary>
/// A named check on a reading. The check itself is a delegate, so a new rule is written as a
/// lambda and nothing else changes. The name is kept beside it because every alert must say
/// which rule it broke, and a delegate has no name.
/// </summary>
public sealed class AlertRule
{
    private readonly Func<RuleContext, string?> _check;

    /// <param name="name">Recorded in each alert; part of the alert's key.</param>
    /// <param name="check">Returns why the rule is broken, or null when it is not.</param>
    public AlertRule(string name, Func<RuleContext, string?> check)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentNullException.ThrowIfNull(check);
        Name = name;
        _check = check;
    }

    public string Name { get; }

    /// <summary>Returns an alert for the current reading if the rule is broken, otherwise null.</summary>
    public Alert? Evaluate(RuleContext context)
    {
        ArgumentNullException.ThrowIfNull(context.Current);
        var reason = _check(context);
        return string.IsNullOrWhiteSpace(reason)
            ? null
            : new Alert(context.Current.StationId, context.Current.Timestamp, Name, reason);
    }

    public override string ToString() => Name;
}

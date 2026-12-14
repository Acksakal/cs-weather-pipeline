using WeatherPipeline.Core.Alerts;
using WeatherPipeline.Core.Models;

namespace WeatherPipeline.Tests.Alerts;

public sealed class AlertRuleTests
{
    private static readonly Reading Reading =
        new("ST-01", new DateTimeOffset(2026, 1, 15, 12, 0, 0, TimeSpan.Zero), 20, 50, 1013, 5);

    [Fact]
    public void Evaluate_CheckReturnsReason_GivesAlertForTheCurrentReading()
    {
        var rule = new AlertRule("Always", _ => "because");

        var alert = rule.Evaluate(new RuleContext(Reading, null));

        Assert.Equal(new Alert("ST-01", Reading.Timestamp, "Always", "because"), alert);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    public void Evaluate_CheckReturnsNoReason_GivesNull(string? reason)
    {
        var rule = new AlertRule("Never", _ => reason);

        Assert.Null(rule.Evaluate(new RuleContext(Reading, null)));
    }

    [Fact]
    public void Evaluate_PassesTheContextToTheCheck()
    {
        RuleContext? seen = null;
        var rule = new AlertRule("Spy", context => { seen = context; return null; });
        var context = new RuleContext(Reading, Reading);

        rule.Evaluate(context);

        Assert.Equal(context, seen);
    }

    [Fact]
    public void Evaluate_DefaultContext_Throws()
    {
        var rule = new AlertRule("Always", _ => "because");

        Assert.Throws<ArgumentNullException>(() => rule.Evaluate(default));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    public void Constructor_BlankName_Throws(string? name)
    {
        Assert.ThrowsAny<ArgumentException>(() => new AlertRule(name!, _ => null));
    }

    [Fact]
    public void Constructor_NullCheck_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => new AlertRule("Rule", null!));
    }

    [Fact]
    public void Gap_IsNullWithoutPreviousReading_OtherwiseTheTimeBetween()
    {
        var later = new Reading("ST-01", Reading.Timestamp.AddMinutes(3), 20, 50, 1013, 5);

        Assert.Null(new RuleContext(Reading, null).Gap);
        Assert.Equal(TimeSpan.FromMinutes(3), new RuleContext(later, Reading).Gap);
    }
}

using WeatherPipeline.Core.Alerts;
using WeatherPipeline.Core.Models;

namespace WeatherPipeline.Tests.Alerts;

public sealed class AlertRulesTests
{
    private static readonly DateTimeOffset Start = new(2026, 1, 15, 12, 0, 0, TimeSpan.Zero);

    private static RuleContext At(double temperature = 20, double wind = 5) =>
        new(new Reading("ST-01", Start, temperature, 50, 1013, wind), null);

    private static RuleContext AfterGap(TimeSpan gap) =>
        new(new Reading("ST-01", Start + gap, 20, 50, 1013, 5), new Reading("ST-01", Start, 20, 50, 1013, 5));

    [Theory]
    [InlineData(30.0, false)] // equal to the limit is not above it
    [InlineData(30.1, true)]
    [InlineData(-5.0, false)]
    public void TemperatureAbove_BreaksOnlyAboveTheLimit(double temperature, bool broken)
    {
        var alert = AlertRules.TemperatureAbove(30).Evaluate(At(temperature));

        Assert.Equal(broken, alert is not null);
    }

    [Fact]
    public void TemperatureAbove_SameRuleTwoLimits_DifferentOutcome() // FR-E4
    {
        var context = At(temperature: 32);

        var low = AlertRules.TemperatureAbove(30).Evaluate(context);
        var high = AlertRules.TemperatureAbove(35).Evaluate(context);

        Assert.NotNull(low);
        Assert.Equal("TemperatureAbove(30)", low.RuleName);
        Assert.Equal("Temperature 32 °C is above 30 °C.", low.Reason);
        Assert.Null(high);
    }

    [Fact]
    public void WindAbove_SameRuleTwoLimits_DifferentOutcome() // FR-E4
    {
        var context = At(wind: 20.5);

        var low = AlertRules.WindAbove(15).Evaluate(context);
        var high = AlertRules.WindAbove(25).Evaluate(context);

        Assert.NotNull(low);
        Assert.Equal("WindAbove(15)", low.RuleName);
        Assert.Equal("Wind 20.5 m/s is above 15 m/s.", low.Reason);
        Assert.Null(high);
    }

    [Fact]
    public void SilentLongerThan_SameRuleTwoLimits_DifferentOutcome() // FR-E4
    {
        var context = AfterGap(TimeSpan.FromMinutes(10));

        var low = AlertRules.SilentLongerThan(TimeSpan.FromMinutes(5)).Evaluate(context);
        var high = AlertRules.SilentLongerThan(TimeSpan.FromMinutes(15)).Evaluate(context);

        Assert.NotNull(low);
        Assert.Equal("SilentLongerThan(00:05:00)", low.RuleName);
        Assert.Equal(Start.AddMinutes(10), low.Timestamp); // when the silence ended
        Assert.Contains("00:10:00", low.Reason);
        Assert.Null(high);
    }

    [Fact]
    public void SilentLongerThan_GapEqualToLimit_IsNotBroken()
    {
        var rule = AlertRules.SilentLongerThan(TimeSpan.FromMinutes(5));

        Assert.Null(rule.Evaluate(AfterGap(TimeSpan.FromMinutes(5))));
    }

    [Fact]
    public void SilentLongerThan_FirstReading_IsNotBroken()
    {
        Assert.Null(AlertRules.SilentLongerThan(TimeSpan.FromMinutes(5)).Evaluate(At()));
    }

    [Fact]
    public void SilentLongerThan_TimeGoesBackwards_IsNotBroken()
    {
        var rule = AlertRules.SilentLongerThan(TimeSpan.FromMinutes(5));

        Assert.Null(rule.Evaluate(AfterGap(TimeSpan.FromHours(-1))));
    }

    [Theory]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    [InlineData(double.NegativeInfinity)]
    public void LimitNotANumber_Throws(double limit)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => AlertRules.TemperatureAbove(limit));
        Assert.Throws<ArgumentOutOfRangeException>(() => AlertRules.WindAbove(limit));
    }

    [Fact]
    public void SilentLongerThan_LimitNotPositive_Throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => AlertRules.SilentLongerThan(TimeSpan.Zero));
        Assert.Throws<ArgumentOutOfRangeException>(() => AlertRules.SilentLongerThan(TimeSpan.FromSeconds(-1)));
    }
}

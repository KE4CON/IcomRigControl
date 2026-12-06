using System;
using System.Collections.Generic;
using System.Linq;
using IcomRigControl.RigModel;
using IcomRigControl.Services;
using Xunit;

namespace IcomRigControl.Tests;

/// <summary>
/// Pure tests for the alert-rule helpers and the rule evaluator (metric selection,
/// comparison, edge+cooldown firing, description, starter rules, settings round-trip).
/// No radio or sink I/O — not in the SerialIo collection.
/// </summary>
public class AlertRulesTests
{
    private static MeterSnapshot Snap(
        double swr = 1.0, double dbm = -90, int s = 1, double power = 0,
        double alc = 0, double volts = 13.8, double amps = 0, long freq = 14_074_000) =>
        new(DateTimeOffset.UtcNow, freq, "USB", dbm, s, power, swr, alc, volts, amps);

    [Theory]
    [InlineData(AlertOp.AtOrAbove, 2.0, 2.0, true)]
    [InlineData(AlertOp.AtOrAbove, 2.0, 1.9, false)]
    [InlineData(AlertOp.AtOrAbove, 2.0, 2.5, true)]
    [InlineData(AlertOp.AtOrBelow, 11.0, 11.0, true)]
    [InlineData(AlertOp.AtOrBelow, 11.0, 12.0, false)]
    [InlineData(AlertOp.AtOrBelow, 11.0, 10.5, true)]
    public void Matches_ComparesCorrectly(AlertOp op, double threshold, double value, bool expected)
        => Assert.Equal(expected, AlertRules.Matches(op, value, threshold));

    [Fact]
    public void MetricValue_SelectsTheRightFieldFromSnapshot()
    {
        var snap = Snap(swr: 3.1, dbm: -42, s: 9, power: 80, alc: 50, volts: 10.5, amps: 12.3);
        Assert.Equal(3.1, AlertRules.MetricValue(AlertMetric.SwrRatio, snap));
        Assert.Equal(-42, AlertRules.MetricValue(AlertMetric.SMeterDbm, snap));
        Assert.Equal(9, AlertRules.MetricValue(AlertMetric.SMeterS, snap));
        Assert.Equal(80, AlertRules.MetricValue(AlertMetric.RfPowerPercent, snap));
        Assert.Equal(50, AlertRules.MetricValue(AlertMetric.AlcLevel, snap));
        Assert.Equal(10.5, AlertRules.MetricValue(AlertMetric.SupplyVoltage, snap));
        Assert.Equal(12.3, AlertRules.MetricValue(AlertMetric.CurrentDraw, snap));
    }

    [Theory]
    // matchingNow, wasMatching, secondsSinceLastFire, cooldown -> expected
    [InlineData(true, false, 1000, 60, true)]    // fresh edge, long past cooldown -> fire
    [InlineData(true, true, 1000, 60, false)]    // already matching (no new edge) -> no fire
    [InlineData(false, false, 1000, 60, false)]  // not matching -> no fire
    [InlineData(true, false, 10, 60, false)]     // edge but still inside cooldown -> no fire
    [InlineData(true, false, 10, 0, true)]       // edge, cooldown disabled -> fire
    public void ShouldFire_IsEdgeTriggeredWithCooldown(
        bool matchingNow, bool wasMatching, double since, int cooldown, bool expected)
        => Assert.Equal(expected, AlertRules.ShouldFire(matchingNow, wasMatching, since, cooldown));

    [Fact]
    public void Evaluate_FiresOnceOnTheRisingEdge_NotEveryPoll()
    {
        var eval = new AlertRuleEvaluator();
        eval.SetRules(new[]
        {
            new AlertRule("High SWR", AlertMetric.SwrRatio, AlertOp.AtOrAbove, 2.0, CooldownSeconds: 60),
        });
        var t0 = DateTimeOffset.UtcNow;

        Assert.Empty(eval.Evaluate(Snap(swr: 1.2), t0));               // below -> nothing
        var first = eval.Evaluate(Snap(swr: 3.0), t0.AddSeconds(1));   // crosses up -> one alert
        Assert.Single(first);
        Assert.Contains("SWR", first[0].Text);

        // Stays high: no repeat firing while it remains above (no new edge).
        Assert.Empty(eval.Evaluate(Snap(swr: 3.0), t0.AddSeconds(2)));
        Assert.Empty(eval.Evaluate(Snap(swr: 3.0), t0.AddSeconds(3)));
    }

    [Fact]
    public void Evaluate_ReArmsAfterDroppingOut_ButCooldownGatesReFire()
    {
        var eval = new AlertRuleEvaluator();
        eval.SetRules(new[]
        {
            new AlertRule("High SWR", AlertMetric.SwrRatio, AlertOp.AtOrAbove, 2.0, CooldownSeconds: 60),
        });
        var t0 = DateTimeOffset.UtcNow;

        Assert.Single(eval.Evaluate(Snap(swr: 3.0), t0));             // first fire
        Assert.Empty(eval.Evaluate(Snap(swr: 1.0), t0.AddSeconds(5))); // drops out (re-arms)

        // Rises again only 5 s later — inside the 60 s cooldown, so no re-fire yet.
        Assert.Empty(eval.Evaluate(Snap(swr: 3.0), t0.AddSeconds(10)));
        Assert.Empty(eval.Evaluate(Snap(swr: 1.0), t0.AddSeconds(15)));

        // Rises again well past the cooldown -> fires again.
        Assert.Single(eval.Evaluate(Snap(swr: 3.0), t0.AddSeconds(200)));
    }

    [Fact]
    public void Evaluate_DisabledRuleNeverFires_AndReArmsWhenReEnabled()
    {
        var eval = new AlertRuleEvaluator();
        eval.SetRules(new[]
        {
            new AlertRule("Low volts", AlertMetric.SupplyVoltage, AlertOp.AtOrBelow, 11.0,
                Enabled: false, CooldownSeconds: 0),
        });
        var t0 = DateTimeOffset.UtcNow;
        Assert.Empty(eval.Evaluate(Snap(volts: 9.0), t0)); // disabled -> nothing

        // Re-enable: a fresh edge should fire immediately (cooldown 0).
        eval.SetRules(new[]
        {
            new AlertRule("Low volts", AlertMetric.SupplyVoltage, AlertOp.AtOrBelow, 11.0,
                Enabled: true, CooldownSeconds: 0),
        });
        Assert.Single(eval.Evaluate(Snap(volts: 9.0), t0.AddSeconds(1)));
    }

    [Fact]
    public void Evaluate_MultipleRulesEachFireIndependently()
    {
        var eval = new AlertRuleEvaluator();
        eval.SetRules(new[]
        {
            new AlertRule("High SWR", AlertMetric.SwrRatio, AlertOp.AtOrAbove, 2.0, CooldownSeconds: 0),
            new AlertRule("Low volts", AlertMetric.SupplyVoltage, AlertOp.AtOrBelow, 11.0, CooldownSeconds: 0),
        });
        var fired = eval.Evaluate(Snap(swr: 3.0, volts: 10.0), DateTimeOffset.UtcNow);
        Assert.Equal(2, fired.Count);
        Assert.Contains(fired, a => a.RuleName == "High SWR");
        Assert.Contains(fired, a => a.RuleName == "Low volts");
    }

    [Fact]
    public void ComposeText_UsesRuleMessageWhenSet_ElseComposes()
    {
        var withMsg = new AlertRule("x", AlertMetric.SwrRatio, AlertOp.AtOrAbove, 2.0, Message: "High SWR");
        Assert.Equal("High SWR (2.3)", AlertRules.ComposeText(withMsg, 2.3));

        var noMsg = new AlertRule("x", AlertMetric.SwrRatio, AlertOp.AtOrAbove, 2.0);
        string composed = AlertRules.ComposeText(noMsg, 2.3);
        Assert.Contains("SWR", composed);
        Assert.Contains("at or above", composed);
        Assert.Contains("2.3", composed);
    }

    [Fact]
    public void Describe_IncludesMetricOperatorThresholdAndActions()
    {
        var r = new AlertRule("x", AlertMetric.SupplyVoltage, AlertOp.AtOrBelow, 11.0,
            NotifyOnScreen: true, Push: true, Speak: false);
        string d = AlertRules.Describe(r);
        Assert.Contains("Supply voltage", d);
        Assert.Contains("≤", d);      // ≤
        Assert.Contains("11", d);
        Assert.Contains("on-screen", d);
        Assert.Contains("phone", d);
    }

    [Fact]
    public void StarterRules_AreSensibleEditableDefaults()
    {
        var rules = AlertRules.StarterRules();
        Assert.Contains(rules, r => r.Metric == AlertMetric.SwrRatio && r.Op == AlertOp.AtOrAbove && r.Threshold == 2.0);
        Assert.Contains(rules, r => r.Metric == AlertMetric.SupplyVoltage && r.Op == AlertOp.AtOrBelow && r.Threshold == 11.0);
    }

    [Fact]
    public void AlertRules_PersistThroughAppSettingsRoundTrip()
    {
        var settings = new AppSettings
        {
            AlertRules = new List<AlertRule>
            {
                new("High SWR", AlertMetric.SwrRatio, AlertOp.AtOrAbove, 2.0,
                    Enabled: true, NotifyOnScreen: true, Push: true, Speak: true, CooldownSeconds: 45, Message: "High SWR"),
            }
        };
        string json = System.Text.Json.JsonSerializer.Serialize(settings);
        var back = System.Text.Json.JsonSerializer.Deserialize<AppSettings>(json)!;

        Assert.Single(back.AlertRules);
        var r = back.AlertRules[0];
        Assert.Equal("High SWR", r.Name);
        Assert.Equal(AlertMetric.SwrRatio, r.Metric);
        Assert.Equal(AlertOp.AtOrAbove, r.Op);
        Assert.Equal(2.0, r.Threshold);
        Assert.True(r.Push);
        Assert.True(r.Speak);
        Assert.Equal(45, r.CooldownSeconds);
    }
}

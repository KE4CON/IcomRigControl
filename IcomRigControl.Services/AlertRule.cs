using System;
using System.Collections.Generic;
using System.Globalization;

namespace IcomRigControl.Services;

/// <summary>Which polled meter value an alert rule watches.</summary>
public enum AlertMetric
{
    SwrRatio,
    SMeterDbm,
    SMeterS,
    RfPowerPercent,
    AlcLevel,
    SupplyVoltage,
    CurrentDraw,
}

/// <summary>How a rule compares the live value to its threshold.</summary>
public enum AlertOp
{
    AtOrAbove,
    AtOrBelow,
}

/// <summary>
/// One operator-defined alert rule: watch a meter value and, when it crosses a
/// threshold, fire the chosen notifications. This is an APP-SIDE watcher — it only
/// reads the radio's meters and raises notifications; it NEVER keys, tunes, or changes
/// the radio (that is the SWR guard's job, which is separate and always on when enabled).
///
/// A rule is edge-triggered: it fires once when the value first crosses into the
/// alerting range, and will not fire again until the value drops back out — with a
/// cooldown as a minimum re-fire interval so a value hovering at the threshold cannot
/// storm. Persisted in AppSettings as a positional record (same mechanism as
/// ScheduledTask / OperatingProfile).
///
/// A blank <see cref="Message"/> means the engine composes a plain-language line from the
/// metric, operator, threshold, and live value.
/// </summary>
public record AlertRule(
    string Name,
    AlertMetric Metric,
    AlertOp Op,
    double Threshold,
    bool Enabled = true,
    bool NotifyOnScreen = true,
    bool Push = false,
    bool Speak = false,
    int CooldownSeconds = 60,
    string Message = "");

/// <summary>
/// A single fired alert — the text to show/push/speak plus the per-action flags from the
/// rule that produced it. Features other than the meter watcher can build one of these
/// and route it through <c>AlertRulesEngine.Raise</c> to reuse the same fan-out.
/// </summary>
public record Alert(
    string RuleName,
    string Text,
    DateTimeOffset Time,
    bool NotifyOnScreen = true,
    bool Push = false,
    bool Speak = false);

/// <summary>
/// Pure helpers for alert rules — metric selection, comparison, the edge+cooldown
/// decision, display formatting, and a small set of sensible starter rules. No radio or
/// settings I/O here, so all of it is unit-testable. The engine (AlertRulesEngine) wires
/// these to the live meter and the notification sinks.
/// </summary>
public static class AlertRules
{
    /// <summary>Pulls the value a metric watches out of a meter snapshot.</summary>
    public static double MetricValue(AlertMetric metric, RigModel.MeterSnapshot s) => metric switch
    {
        AlertMetric.SwrRatio       => s.SwrRatio,
        AlertMetric.SMeterDbm      => s.SMeterDbm,
        AlertMetric.SMeterS        => s.SMeterS,
        AlertMetric.RfPowerPercent => s.RfPowerPercent,
        AlertMetric.AlcLevel       => s.AlcLevel,
        AlertMetric.SupplyVoltage  => s.SupplyVoltage,
        AlertMetric.CurrentDraw    => s.CurrentDraw,
        _ => 0.0,
    };

    /// <summary>True when <paramref name="value"/> satisfies the comparison.</summary>
    public static bool Matches(AlertOp op, double value, double threshold) =>
        op == AlertOp.AtOrAbove ? value >= threshold : value <= threshold;

    /// <summary>
    /// The edge + cooldown decision, pure. Fire only on a false→true transition (the value
    /// just crossed into the alerting range) and only once the cooldown since the last fire
    /// has elapsed. A cooldown of 0 or less means "no minimum interval" (still edge-gated).
    /// </summary>
    public static bool ShouldFire(bool matchingNow, bool wasMatching, double secondsSinceLastFire, int cooldownSeconds) =>
        matchingNow && !wasMatching && (cooldownSeconds <= 0 || secondsSinceLastFire >= cooldownSeconds);

    /// <summary>A short human label for a metric, e.g. "SWR", "Supply voltage".</summary>
    public static string MetricLabel(AlertMetric metric) => metric switch
    {
        AlertMetric.SwrRatio       => "SWR",
        AlertMetric.SMeterDbm      => "Signal (dBm)",
        AlertMetric.SMeterS        => "S-meter (S-units)",
        AlertMetric.RfPowerPercent => "Power (%)",
        AlertMetric.AlcLevel       => "ALC",
        AlertMetric.SupplyVoltage  => "Supply voltage",
        AlertMetric.CurrentDraw    => "Current draw",
        _ => metric.ToString(),
    };

    /// <summary>A one-line description of a rule for the list UI.</summary>
    public static string Describe(AlertRule r)
    {
        string op = r.Op == AlertOp.AtOrAbove ? "≥" : "≤"; // ≥ / ≤
        string actions = ActionSummary(r);
        string tail = actions.Length > 0 ? $"  → {actions}" : "";
        return $"{MetricLabel(r.Metric)} {op} {Format(r.Threshold)}{tail}";
    }

    private static string ActionSummary(AlertRule r)
    {
        var parts = new List<string>();
        if (r.NotifyOnScreen) parts.Add("on-screen");
        if (r.Push) parts.Add("phone");
        if (r.Speak) parts.Add("voice");
        return string.Join(" + ", parts);
    }

    /// <summary>
    /// The alert text for a fired rule: the rule's own Message if set, otherwise a
    /// composed plain-language line including the live value.
    /// </summary>
    public static string ComposeText(AlertRule r, double liveValue)
    {
        string op = r.Op == AlertOp.AtOrAbove ? "at or above" : "at or below";
        string composed = $"{MetricLabel(r.Metric)} {op} {Format(r.Threshold)} — now {Format(liveValue)}";
        return string.IsNullOrWhiteSpace(r.Message)
            ? composed
            : $"{r.Message.Trim()} ({Format(liveValue)})";
    }

    private static string Format(double v) =>
        (v == Math.Floor(v) ? v.ToString("0", CultureInfo.InvariantCulture)
                            : v.ToString("0.0#", CultureInfo.InvariantCulture));

    /// <summary>
    /// A few sensible starter rules the operator can add and then edit freely. These are
    /// operator PREFERENCES (editable), not claims about any specific radio's limits:
    /// a 2:1 high-SWR warning and a 11.0 V low-supply warning for a nominal 12 V station.
    /// </summary>
    public static IReadOnlyList<AlertRule> StarterRules() => new[]
    {
        new AlertRule("High SWR", AlertMetric.SwrRatio, AlertOp.AtOrAbove, 2.0,
            Enabled: true, NotifyOnScreen: true, Push: false, Speak: true, CooldownSeconds: 30,
            Message: "High SWR"),
        new AlertRule("Low supply voltage", AlertMetric.SupplyVoltage, AlertOp.AtOrBelow, 11.0,
            Enabled: true, NotifyOnScreen: true, Push: true, Speak: false, CooldownSeconds: 120,
            Message: "Supply voltage is low"),
    };
}

/// <summary>
/// The pure rule evaluator: holds the current rule set plus each rule's edge/cooldown
/// state, and returns the alerts to fire for a given meter snapshot. No radio, no sinks,
/// no I/O — fully unit-testable. The engine owns one of these and feeds it meter
/// snapshots; it produces <see cref="Alert"/>s which the engine fans out.
/// </summary>
public sealed class AlertRuleEvaluator
{
    private IReadOnlyList<AlertRule> _rules = Array.Empty<AlertRule>();
    // Parallel per-rule state (by index into _rules): was the value matching last time,
    // and when did this rule last fire.
    private bool[] _wasMatching = Array.Empty<bool>();
    private DateTimeOffset[] _lastFired = Array.Empty<DateTimeOffset>();

    public void SetRules(IEnumerable<AlertRule> rules)
    {
        _rules = new List<AlertRule>(rules);
        _wasMatching = new bool[_rules.Count];
        _lastFired = new DateTimeOffset[_rules.Count]; // DateTimeOffset.MinValue => never fired
    }

    public IReadOnlyList<AlertRule> Rules => _rules;

    /// <summary>
    /// Evaluates every enabled rule against the snapshot and returns the alerts that fire
    /// now (edge-triggered + cooldown). Updates internal state as a side effect, so call
    /// it once per snapshot in order.
    /// </summary>
    public IReadOnlyList<Alert> Evaluate(RigModel.MeterSnapshot snap, DateTimeOffset now)
    {
        var fired = new List<Alert>();
        for (int i = 0; i < _rules.Count; i++)
        {
            var r = _rules[i];
            if (!r.Enabled)
            {
                _wasMatching[i] = false; // a disabled rule re-arms so it can edge-trigger when re-enabled
                continue;
            }

            double value = AlertRules.MetricValue(r.Metric, snap);
            bool matching = AlertRules.Matches(r.Op, value, r.Threshold);
            double since = _lastFired[i] == default
                ? double.PositiveInfinity
                : (now - _lastFired[i]).TotalSeconds;

            if (AlertRules.ShouldFire(matching, _wasMatching[i], since, r.CooldownSeconds))
            {
                _lastFired[i] = now;
                fired.Add(new Alert(
                    r.Name,
                    AlertRules.ComposeText(r, value),
                    now,
                    r.NotifyOnScreen, r.Push, r.Speak));
            }

            _wasMatching[i] = matching;
        }
        return fired;
    }
}

using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using IcomRigControl.RigModel;

namespace IcomRigControl.Services;

/// <summary>
/// Watches the radio's live meters and raises the operator's alert rules
/// (<see cref="AlertRule"/>) through three optional sinks: an on-screen event the UI
/// subscribes to, a phone push (ntfy), and a spoken announcement. RECEIVE/READ-ONLY —
/// it only reads meters and notifies; it never keys, tunes, or changes the radio.
///
/// The rule logic lives in the pure <see cref="AlertRuleEvaluator"/> so it is unit-tested
/// without a radio; this engine is the thin wiring: subscribe to MeterUpdated, hand each
/// snapshot to the evaluator, and fan out whatever fires. Other features can route their
/// own alerts through the same sinks by calling <see cref="Raise"/>.
/// </summary>
public sealed class AlertRulesEngine : IDisposable
{
    private readonly Transceiver _rig;
    private readonly AlertRuleEvaluator _evaluator = new();
    private readonly Func<DateTimeOffset> _now;
    private bool _disposed;

    /// Fired for every alert (so the UI can show a banner and keep a history). The UI
    /// decides whether to surface it based on <see cref="Alert.NotifyOnScreen"/>.
    public event Action<Alert>? Alerted;

    /// Optional phone-push sink (wire to PushNotifier). Called only when the alert's
    /// Push flag is set.
    public Func<Alert, Task>? PushSink { get; set; }

    /// Optional voice sink (wire to VoiceAnnouncer). Called only when the alert's Speak
    /// flag is set.
    public Action<Alert>? SpeakSink { get; set; }

    public AlertRulesEngine(Transceiver rig, Func<DateTimeOffset>? now = null)
    {
        _rig = rig;
        _now = now ?? (() => DateTimeOffset.UtcNow);
        _rig.MeterUpdated += OnMeter;
    }

    /// <summary>Replace the active rule set (resets each rule's edge/cooldown state).</summary>
    public void SetRules(IEnumerable<AlertRule> rules) => _evaluator.SetRules(rules);

    public IReadOnlyList<AlertRule> Rules => _evaluator.Rules;

    private void OnMeter(object? sender, MeterSnapshot m)
    {
        if (_disposed) return;
        foreach (var alert in _evaluator.Evaluate(m, _now()))
            Dispatch(alert);
    }

    /// <summary>
    /// Route an externally-built alert through the same fan-out (on-screen / push / voice),
    /// respecting its action flags. Lets other features reuse the notification plumbing
    /// without re-implementing it.
    /// </summary>
    public void Raise(Alert alert)
    {
        if (_disposed) return;
        Dispatch(alert);
    }

    private void Dispatch(Alert alert)
    {
        // The on-screen event always fires; the UI filters on NotifyOnScreen.
        try { Alerted?.Invoke(alert); } catch { /* a UI handler must never break the meter loop */ }

        if (alert.Push && PushSink is not null)
            _ = SafePushAsync(alert);

        if (alert.Speak && SpeakSink is not null)
        {
            try { SpeakSink.Invoke(alert); } catch { /* voice is best-effort */ }
        }
    }

    private async Task SafePushAsync(Alert alert)
    {
        try { await PushSink!(alert).ConfigureAwait(false); }
        catch { /* push is best-effort, never throws into the meter loop */ }
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        _rig.MeterUpdated -= OnMeter;
    }
}

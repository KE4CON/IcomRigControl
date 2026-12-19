using IcomRigControl.CivEngine;
using IcomRigControl.RigModel;

namespace IcomRigControl.Services;

/// How a tune carrier or sweep ended.
public enum TuneOutcome
{
    /// The sweep visited every step.
    Completed,
    /// The operator pressed Stop (or Esc), or something else unkeyed the radio.
    Stopped,
    /// The tune carrier reached its time limit and unkeyed itself.
    TimedOut,
    /// Receive-Only (TX inhibit) is on — nothing was keyed.
    Inhibited,
    /// The radio keyed but its power meter showed no RF in this mode.
    NoCarrier,
    /// The power reading rose above the tune cap, so the carrier was dropped.
    OverPower,
    /// The frequency is outside the bands the tune carrier may use.
    OutOfBand,
    /// The radio stopped answering, or would not report the settings needed to put it back.
    NoReply,
    /// A tune carrier or sweep is already running.
    Busy,
}

/// <summary>
/// The Tune window's transmit side: a low-power, time-limited tune carrier and an
/// analyzer-style SWR sweep (key briefly at each step, read SWR, unkey, move on).
///
/// Safety (CLAUDE.md "Transmit inhibit" / P8 gated side effects):
///  - Keys ONLY through <see cref="Transceiver.SetPttAsync"/>, which refuses while
///    Receive-Only is on; checks that after keying.
///  - Reads the radio's mode, data mode, filter and RF power setting FIRST and refuses
///    to start if it cannot (it could not put them back). Puts them, and the frequency
///    (after a sweep), back afterward — always, in a finally.
///  - Power is set to a cap of <see cref="MinPowerPercent"/>–<see cref="MaxPowerPercent"/>
///    percent before keying; if the power reading rises more than
///    <see cref="OverPowerMarginPercent"/> above the cap it unkeys (<see cref="TuneOutcome.OverPower"/>).
///  - The carrier unkeys itself after at most <see cref="MaxKeySeconds"/> seconds; the
///    sweep keys for about a third of a second per step, at most <see cref="SwrSweepPlanner.MaxSteps"/> steps.
///  - Only inside a ham band, away from the edges, never on 60 m (<see cref="SwrSweepPlanner"/>).
///  - If no RF shows on the power meter after keying, it unkeys (<see cref="TuneOutcome.NoCarrier"/>).
///  - While keyed it sets <see cref="Transceiver.TuneCarrierPowerCapPercent"/>, so the SWR
///    guard does not unkey on the high SWR of an antenna that is still being tuned.
///
/// HONEST GATE: which radio modes give a steady carrier on a CI-V PTT is NOT yet confirmed
/// on hardware. RTTY (FSK idles on its mark tone), AM and FM are offered; the no-carrier
/// check catches a mode that stays silent. Pending the hardware session.
/// </summary>
public sealed class TuneCarrierController
{
    public const int MinPowerPercent = 1;
    public const int MaxPowerPercent = 25;
    public const int DefaultPowerPercent = 10;
    public const int MaxKeySeconds = 30;
    public const int DefaultKeySeconds = 10;
    public const double OverPowerMarginPercent = 15;

    /// Modes the carrier can be sent in. RTTY first (the default).
    public static readonly IReadOnlyList<string> CarrierModes = new[] { "RTTY", "AM", "FM" };

    private readonly Transceiver _rig;
    private readonly RadioModel _model;
    private int _busy;
    private CancellationTokenSource? _cts;

    /// After keying, how long to wait before the first reading (the radio's power ramps up).
    public TimeSpan SettleTime { get; init; } = TimeSpan.FromMilliseconds(250);
    /// Sweep: receive time between steps.
    public TimeSpan StepGap { get; init; } = TimeSpan.FromMilliseconds(100);
    /// Sweep: pause after changing frequency, before keying.
    public TimeSpan RetuneDelay { get; init; } = TimeSpan.FromMilliseconds(60);
    /// Carrier: how often the power reading is checked while keyed.
    public TimeSpan CheckInterval { get; init; } = TimeSpan.FromMilliseconds(100);
    /// How long to wait for any one reply from the radio.
    public int ReplyTimeoutMs { get; init; } = 500;

    public bool IsBusy => Volatile.Read(ref _busy) != 0;

    /// Set when putting the radio back after the last run hit an error (for example
    /// the connection dropped) — the window shows it so the operator checks the radio's
    /// power, mode and frequency by hand. Null when everything was put back.
    public string? RestoreProblem { get; private set; }

    public TuneCarrierController(Transceiver rig, RadioModel model)
    {
        _rig = rig;
        _model = model;
    }

    /// The RF power level (14 0A, raw 0-255 = 0-100 %) for a cap in percent.
    public static int PowerPercentToRaw(int percent) =>
        (int)Math.Round(Math.Clamp(percent, MinPowerPercent, MaxPowerPercent) * 255.0 / 100.0);

    /// Unkey now (Stop button / Esc). Safe to call at any time.
    public void Stop()
    {
        try { _cts?.Cancel(); } catch (ObjectDisposedException) { /* the run already finished */ }
        _ = _rig.SetPttAsync(false);
    }

    private sealed record SavedState(long FrequencyHz, OperatingModeState Mode, int PowerRaw);

    /// Key a steady low-power carrier until Stop, the time limit, or a safety check ends it.
    public async Task<TuneOutcome> RunCarrierAsync(int powerPercent, string mode, TimeSpan maxKeyTime, CancellationToken ct = default)
    {
        if (Interlocked.Exchange(ref _busy, 1) != 0) return TuneOutcome.Busy;
        powerPercent = Math.Clamp(powerPercent, MinPowerPercent, MaxPowerPercent);
        if (maxKeyTime > TimeSpan.FromSeconds(MaxKeySeconds)) maxKeyTime = TimeSpan.FromSeconds(MaxKeySeconds);
        SavedState? saved = null;
        _cts = CancellationTokenSource.CreateLinkedTokenSource(ct);
        var token = _cts.Token;
        try
        {
            if (_rig.TransmitInhibited) return TuneOutcome.Inhibited;
            if (SwrSweepPlanner.TransmitBandFor(_model, _rig.FrequencyHz) is null) return TuneOutcome.OutOfBand;

            saved = await PrepareAsync(powerPercent, mode, token);
            if (saved is null) return TuneOutcome.NoReply;

            _rig.TuneCarrierPowerCapPercent = powerPercent;
            await _rig.SetPttAsync(true, token);
            if (!_rig.PttActive) return TuneOutcome.Inhibited;

            var keyedAt = DateTime.UtcNow;
            var lastReply = keyedAt;
            await Task.Delay(SettleTime, token);
            while (true)
            {
                if (!_rig.PttActive) return TuneOutcome.Stopped;
                if (DateTime.UtcNow - keyedAt >= maxKeyTime) return TuneOutcome.TimedOut;

                var r = await _rig.ReadSwrNowAsync(ReplyTimeoutMs, token);
                if (r is { } reading)
                {
                    lastReply = DateTime.UtcNow;
                    if (reading.PowerPercent > powerPercent + OverPowerMarginPercent) return TuneOutcome.OverPower;
                    if (reading.PowerPercent < SwrTuneSession.MinCarrierPowerPercent) return TuneOutcome.NoCarrier;
                }
                else if (DateTime.UtcNow - lastReply > TimeSpan.FromMilliseconds(ReplyTimeoutMs * 3))
                {
                    return TuneOutcome.NoReply;
                }
                await Task.Delay(CheckInterval, token);
            }
        }
        catch (OperationCanceledException)
        {
            return TuneOutcome.Stopped;
        }
        finally
        {
            await FinishAsync(saved, restoreFrequency: false);
        }
    }

    /// Step across the plan, keying briefly at each frequency and reporting each point.
    public async Task<(TuneOutcome Outcome, IReadOnlyList<SwrPoint> Points)> RunSweepAsync(
        SwrSweepPlan plan, int powerPercent, string mode, IProgress<SwrPoint>? progress = null, CancellationToken ct = default)
    {
        var points = new List<SwrPoint>();
        if (Interlocked.Exchange(ref _busy, 1) != 0) return (TuneOutcome.Busy, points);
        powerPercent = Math.Clamp(powerPercent, MinPowerPercent, MaxPowerPercent);
        SavedState? saved = null;
        _cts = CancellationTokenSource.CreateLinkedTokenSource(ct);
        var token = _cts.Token;
        try
        {
            if (_rig.TransmitInhibited) return (TuneOutcome.Inhibited, points);
            foreach (var f in plan.FrequenciesHz)
                if (SwrSweepPlanner.TransmitBandFor(_model, f) is null) return (TuneOutcome.OutOfBand, points);

            saved = await PrepareAsync(powerPercent, mode, token);
            if (saved is null) return (TuneOutcome.NoReply, points);

            _rig.TuneCarrierPowerCapPercent = powerPercent;
            int noCarrier = 0, noReply = 0;
            foreach (var f in plan.FrequenciesHz)
            {
                token.ThrowIfCancellationRequested();
                await _rig.SetFrequencyAsync(f, token);
                await Task.Delay(RetuneDelay, token);

                await _rig.SetPttAsync(true, token);
                if (!_rig.PttActive) return (TuneOutcome.Inhibited, points);
                SwrReading? r;
                try
                {
                    await Task.Delay(SettleTime, token);
                    r = await _rig.ReadSwrNowAsync(ReplyTimeoutMs, token);
                }
                finally
                {
                    await _rig.SetPttAsync(false, CancellationToken.None);
                }

                if (r is not { } reading)
                {
                    if (++noReply >= 3) return (TuneOutcome.NoReply, points);
                    continue;
                }
                if (reading.PowerPercent > powerPercent + OverPowerMarginPercent) return (TuneOutcome.OverPower, points);
                if (reading.PowerPercent < SwrTuneSession.MinCarrierPowerPercent)
                {
                    if (points.Count == 0 && ++noCarrier >= 2) return (TuneOutcome.NoCarrier, points);
                    continue;
                }

                var p = new SwrPoint(reading.Timestamp, f, reading.Swr, reading.PowerPercent);
                points.Add(p);
                progress?.Report(p);
                await Task.Delay(StepGap, token);
            }
            return (TuneOutcome.Completed, points);
        }
        catch (OperationCanceledException)
        {
            return (TuneOutcome.Stopped, points);
        }
        finally
        {
            await FinishAsync(saved, restoreFrequency: true);
        }
    }

    /// Read what must be put back, then set the tune power and mode. Null if the
    /// radio did not report its mode or power (nothing has been changed then).
    private async Task<SavedState?> PrepareAsync(int powerPercent, string mode, CancellationToken ct)
    {
        long freq = _rig.FrequencyHz;
        var modeState = await _rig.QueryModeStateAsync(ReplyTimeoutMs, ct);
        if (modeState is null) return null;
        var powerRaw = await _rig.QueryLevelAsync(CivCommands.RfPower, ReplyTimeoutMs, ct);
        if (powerRaw is null) return null;

        var saved = new SavedState(freq, modeState.Value, powerRaw.Value);
        // Power down FIRST, then change mode — never key before both are done.
        await _rig.SetLevelAsync(CivCommands.RfPower, PowerPercentToRaw(powerPercent), ct);
        await _rig.SetModeAsync(CarrierModes.Contains(mode) ? mode : CarrierModes[0], ct);
        return saved;
    }

    /// Always: unkey, clear the tune cap, and put the radio back. Never throws;
    /// any failure is recorded in <see cref="RestoreProblem"/>.
    private async Task FinishAsync(SavedState? saved, bool restoreFrequency)
    {
        var problems = new List<string>();
        async Task Try(string what, Func<Task> step)
        {
            try { await step(); }
            catch (Exception ex) { problems.Add($"{what}: {ex.Message}"); }
        }

        await Try("unkey", () => _rig.SetPttAsync(false, CancellationToken.None));
        _rig.TuneCarrierPowerCapPercent = null;
        if (saved is not null)
        {
            await Try("power", () => _rig.SetLevelAsync(CivCommands.RfPower, saved.PowerRaw, CancellationToken.None));
            await Try("mode", () => _rig.RestoreModeStateAsync(saved.Mode, CancellationToken.None));
            if (restoreFrequency)
                await Try("frequency", () => _rig.SetFrequencyAsync(saved.FrequencyHz, CancellationToken.None));
        }
        RestoreProblem = problems.Count == 0 ? null : string.Join("; ", problems);
        var cts = Interlocked.Exchange(ref _cts, null);
        cts?.Dispose();
        Volatile.Write(ref _busy, 0);
    }
}

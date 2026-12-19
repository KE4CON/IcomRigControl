using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using IcomRigControl.RigModel;
using IcomRigControl.Services;
using IcomRigControl.UI.Views;

namespace IcomRigControl.UI.ViewModels;

/// <summary>
/// The Antenna Tuning (SWR) window: fast, lag-free SWR while you tune a screwdriver
/// or a magnetic loop, a best-SWR marker, an SWR-over-time trace, a RigExpert-style
/// SWR-against-frequency graph, a tuning tone, a capped low-power tune carrier and an
/// analyzer-style sweep. The window owns the fast Po+SWR poll for as long as it is open
/// (<see cref="Transceiver.BeginTunePolling"/>); everything that keys goes through
/// <see cref="TuneCarrierController"/> (Receive-Only, power cap, time limit, band limits).
/// </summary>
public partial class AntennaTuneViewModel : ViewModelBase, IDisposable
{
    /// The fast tune poll: Po + SWR every 100 ms — about ten readings a second.
    public static readonly TimeSpan TunePollInterval = TimeSpan.FromMilliseconds(100);
    private const double TraceSeconds = 30;
    private const int ToneSampleRate = 48000;

    private readonly Transceiver _rig;
    private readonly RadioModel _model;
    private readonly IAudioPlayer? _tonePlayer;
    private readonly SwrTuneSession _session = new() { HistoryWindow = TimeSpan.FromSeconds(TraceSeconds) };
    private readonly TuneCarrierController _carrier;
    private IDisposable? _tunePoll;
    private CancellationTokenSource? _toneCts;
    private DateTimeOffset _lastLive = DateTimeOffset.MinValue;
    private long _curveMinHz, _curveMaxHz;
    private int _refreshQueued;
    private bool _disposed;

    public IReadOnlyList<string> CarrierModes => TuneCarrierController.CarrierModes;

    [ObservableProperty] private double _currentSwr = 1.0;
    [ObservableProperty] private double _bestSwr;
    [ObservableProperty] private bool _isLive;
    [ObservableProperty] private string _swrText = "—";
    [ObservableProperty] private string _powerText = "—";
    [ObservableProperty] private string _frequencyText = "";
    [ObservableProperty] private string _bestText = "Best: no reading yet";
    [ObservableProperty] private string _resonanceText = "";
    [ObservableProperty] private SwrChartModel? _timeChart;
    [ObservableProperty] private SwrChartModel? _frequencyChart;

    [ObservableProperty] private bool _toneOn;
    [ObservableProperty] private string _toneButtonText = "🔈 Tone: off";

    [ObservableProperty] private decimal? _carrierPowerPercent = TuneCarrierController.DefaultPowerPercent;
    [ObservableProperty] private string _selectedCarrierMode = TuneCarrierController.CarrierModes[0];
    [ObservableProperty] private decimal? _carrierSeconds = TuneCarrierController.DefaultKeySeconds;
    [ObservableProperty] private decimal? _sweepStartKHz;
    [ObservableProperty] private decimal? _sweepStopKHz;
    [ObservableProperty] private decimal? _sweepSteps = SwrSweepPlanner.DefaultSteps;

    [ObservableProperty] private bool _isTransmitting;
    [ObservableProperty] private string _status =
        "Readings come in about ten times a second while this window is open. The radio only measures SWR while it transmits: " +
        "key a tune carrier below, or key the radio yourself at low power.";

    public AntennaTuneViewModel(Transceiver rig, IAudioPlayer? tonePlayer)
    {
        _rig = rig;
        _model = rig.Model;
        _tonePlayer = tonePlayer;
        _carrier = new TuneCarrierController(rig, _model);
        _rig.SwrMeasured += OnSwrMeasured;
        UseDialRange();
        Refresh();
    }

    /// Called when the window opens: switch the meter poll to fast Po + SWR.
    public void Start() => _tunePoll ??= _rig.BeginTunePolling(TunePollInterval);

    private void OnSwrMeasured(object? sender, SwrReading r)
    {
        if (!_session.Add(r)) return;
        _lastLive = r.Timestamp;
        if (r.FrequencyHz > 0) WidenCurve(r.FrequencyHz);
        // Coalesce: at most one UI refresh queued at a time.
        if (Interlocked.Exchange(ref _refreshQueued, 1) == 0)
            Dispatcher.UIThread.Post(() => { Interlocked.Exchange(ref _refreshQueued, 0); Refresh(); });
    }

    private void WidenCurve(long hz)
    {
        if (_curveMinHz == 0 || hz < _curveMinHz) _curveMinHz = hz;
        if (_curveMaxHz == 0 || hz > _curveMaxHz) _curveMaxHz = hz;
        if (_curveMaxHz - _curveMinHz < 10_000)
        {
            long mid = (_curveMinHz + _curveMaxHz) / 2;
            _curveMinHz = mid - 5_000;
            _curveMaxHz = mid + 5_000;
        }
    }

    private void Refresh()
    {
        var now = DateTimeOffset.UtcNow;
        var latest = _session.Latest;
        IsLive = latest is not null && (now - _lastLive).TotalMilliseconds < 1000;
        if (latest is not null)
        {
            CurrentSwr = latest.Swr;
            SwrText = latest.Swr >= SwrScale.Max ? "6.0+:1" : $"{latest.Swr:0.00}:1";
            PowerText = $"{latest.PowerPercent:0}% power";
        }
        if (!IsLive) PowerText = "receiving (no RF)";
        FrequencyText = _rig.FrequencyHz > 0 ? $"Dial {_rig.FrequencyHz / 1e6:0.0000} MHz" : "";

        var best = _session.Best;
        BestSwr = best?.Swr ?? 0;
        BestText = best is null
            ? "Best: no reading yet"
            : $"Best: {best.Swr:0.00}:1 at {best.FrequencyHz / 1e6:0.0000} MHz ({best.Time.ToLocalTime():HH:mm:ss})";

        var curve = _session.FrequencyCurve;
        var curveMin = _session.CurveMinimum;
        ResonanceText = curveMin is null || curve.Count < 3
            ? ""
            : $"Lowest SWR on the graph: {curveMin.Swr:0.00}:1 at {curveMin.FrequencyHz / 1e6:0.0000} MHz";
        TimeChart = new SwrChartModel(_session.History, best, ByFrequency: false, Now: now, WindowSeconds: TraceSeconds);
        FrequencyChart = new SwrChartModel(curve, curveMin, ByFrequency: true, MinHz: _curveMinHz, MaxHz: _curveMaxHz);
    }

    // ── Tone ─────────────────────────────────────────────────────────────────

    [RelayCommand]
    private void ToggleTone()
    {
        if (_tonePlayer is null)
        {
            Status = "No sound output is available on this computer, so the tone can't play.";
            return;
        }
        ToneOn = !ToneOn;
        ToneButtonText = ToneOn ? "🔊 Tone: on" : "🔈 Tone: off";
        _toneCts?.Cancel();
        _toneCts = null;
        if (ToneOn)
        {
            _toneCts = new CancellationTokenSource();
            var token = _toneCts.Token;
            _ = Task.Run(() => ToneLoopAsync(token));
        }
    }

    /// Beeps through the computer's speakers (never the radio) while readings come in.
    /// Higher pitch = lower SWR. Each beep waits for the last to finish, so it paces
    /// itself on every platform's player.
    private async Task ToneLoopAsync(CancellationToken ct)
    {
        try
        {
            while (!ct.IsCancellationRequested)
            {
                var latest = _session.Latest;
                if (latest is not null && (DateTimeOffset.UtcNow - _lastLive).TotalMilliseconds < 1000)
                {
                    var beep = SwrTone.Beep(SwrTone.PitchHz(latest.Swr), 120, ToneSampleRate);
                    await _tonePlayer!.PlayAsync(beep, ToneSampleRate, deviceName: null);
                    await Task.Delay(60, ct);
                }
                else
                {
                    await Task.Delay(100, ct);
                }
            }
        }
        catch (OperationCanceledException) { /* tone switched off */ }
        catch (Exception ex)
        {
            Dispatcher.UIThread.Post(() =>
            {
                ToneOn = false;
                ToneButtonText = "🔈 Tone: off";
                Status = $"The tone stopped: {ex.Message}";
            });
        }
    }

    // ── Traces ───────────────────────────────────────────────────────────────

    [RelayCommand]
    private void ResetTraces()
    {
        _session.Reset();
        _curveMinHz = _curveMaxHz = 0;
        Refresh();
        Status = "Cleared. The best-SWR marker starts over.";
    }

    /// Put the sweep range around the dial frequency (±50 kHz, kept inside the band).
    [RelayCommand]
    private void UseDialRange()
    {
        var r = SwrSweepPlanner.DefaultRange(_model, _rig.FrequencyHz);
        if (r is null) return;
        SweepStartKHz = r.Value.StartHz / 1000m;
        SweepStopKHz = r.Value.StopHz / 1000m;
    }

    /// Tune the radio (receive only) to the lowest point on the SWR graph.
    [RelayCommand]
    private async Task TuneToLowest()
    {
        var min = _session.CurveMinimum;
        if (min is null) { Status = "There is no SWR graph yet — run a sweep first."; return; }
        if (IsTransmitting) return;
        await _rig.SetFrequencyAsync(min.FrequencyHz);
        Status = $"Tuned to {min.FrequencyHz / 1e6:0.0000} MHz, where the graph shows {min.Swr:0.00}:1.";
        Refresh();
    }

    // ── Transmit: tune carrier and sweep ─────────────────────────────────────

    [RelayCommand]
    private async Task StartCarrier()
    {
        if (IsTransmitting) return;
        int power = (int)(CarrierPowerPercent ?? TuneCarrierController.DefaultPowerPercent);
        int seconds = (int)Math.Clamp(CarrierSeconds ?? TuneCarrierController.DefaultKeySeconds, 1, TuneCarrierController.MaxKeySeconds);
        IsTransmitting = true;
        Status = $"Tune carrier ON — {SelectedCarrierMode}, {power}% power, unkeys by itself after {seconds} s. Press Stop or Esc to unkey now.";
        try
        {
            var outcome = await Task.Run(() => _carrier.RunCarrierAsync(power, SelectedCarrierMode, TimeSpan.FromSeconds(seconds)));
            Status = Describe(outcome, sweep: false);
        }
        catch (Exception ex)
        {
            Status = $"Tune carrier error: {ex.Message}. The radio has been unkeyed.";
        }
        finally
        {
            IsTransmitting = false;
            Refresh();
        }
    }

    [RelayCommand]
    private async Task StartSweep()
    {
        if (IsTransmitting) return;
        long start = (long)((SweepStartKHz ?? 0) * 1000m), stop = (long)((SweepStopKHz ?? 0) * 1000m);
        var (plan, error) = SwrSweepPlanner.Plan(_model, start, stop, (int)(SweepSteps ?? SwrSweepPlanner.DefaultSteps));
        if (plan is null) { Status = error ?? "That sweep isn't allowed."; return; }
        int power = (int)(CarrierPowerPercent ?? TuneCarrierController.DefaultPowerPercent);

        _session.ClearFrequencyCurve();
        _curveMinHz = start;
        _curveMaxHz = stop;
        Refresh();
        IsTransmitting = true;
        Status = $"Sweeping {plan.FrequenciesHz.Count} steps across {start / 1e6:0.000}–{stop / 1e6:0.000} MHz at {power}% power… Stop or Esc unkeys now.";
        var progress = new Progress<SwrPoint>(p =>
        {
            _session.AddSweepPoint(p);
            Refresh();
        });
        try
        {
            var (outcome, points) = await Task.Run(() => _carrier.RunSweepAsync(plan, power, SelectedCarrierMode, progress));
            Status = Describe(outcome, sweep: true, points.Count, plan.FrequenciesHz.Count);
        }
        catch (Exception ex)
        {
            Status = $"Sweep error: {ex.Message}. The radio has been unkeyed.";
        }
        finally
        {
            IsTransmitting = false;
            Refresh();
        }
    }

    /// Stop button and Esc: unkey now.
    [RelayCommand]
    public void StopTransmit() => _carrier.Stop();

    private string Describe(TuneOutcome o, bool sweep, int measured = 0, int steps = 0)
    {
        string text = o switch
        {
            TuneOutcome.Completed => $"Sweep done: {measured} of {steps} steps measured. " +
                                     (_session.CurveMinimum is { } m ? $"Lowest SWR {m.Swr:0.00}:1 at {m.FrequencyHz / 1e6:0.0000} MHz. " : "") +
                                     "Your frequency, mode and power are back as they were.",
            TuneOutcome.Stopped => (sweep ? $"Sweep stopped after {measured} steps." : "Tune carrier stopped.") + " Unkeyed; your mode and power are back.",
            TuneOutcome.TimedOut => "Tune carrier reached its time limit and unkeyed itself. Your mode and power are back.",
            TuneOutcome.Inhibited => "Not keyed — Receive-Only (TX inhibit) is on. Clear it on the main window first.",
            TuneOutcome.NoCarrier => $"The radio keyed but showed no power in {SelectedCarrierMode} mode, so it was unkeyed. Try AM or FM as the carrier mode.",
            TuneOutcome.OverPower => "Unkeyed: the power reading went above the tune limit (was the power knob turned up?).",
            TuneOutcome.OutOfBand => "Not keyed — that frequency is outside the ham bands the tune carrier may use (or on 60 m, or within 5 kHz of a band edge).",
            TuneOutcome.NoReply => "Not keyed (or unkeyed) — the radio didn't answer, so its power and mode couldn't be read and put back.",
            TuneOutcome.Busy => "A tune carrier or sweep is already running.",
            _ => o.ToString(),
        };
        if (_carrier.RestoreProblem is { } problem)
            text += $" ⚠ Couldn't put everything back ({problem}) — check the radio's power, mode and frequency.";
        return text;
    }

    /// Screenshot harness only: fill the graphs with a realistic worked example
    /// (a magnetic loop's sharp dip at 14.074 MHz, and a screwdriver sweep in time).
    internal void SeedDemo()
    {
        // Stop listening to the demo radio so its made-up meters don't mix in.
        _rig.SwrMeasured -= OnSwrMeasured;
        _session.Reset();
        var t0 = DateTimeOffset.UtcNow.AddSeconds(-TraceSeconds + 3);
        var dipTime = t0.AddSeconds(15);
        for (int i = 0; i <= 20; i++)
        {
            long hz = 14_024_000 + i * 5_000;
            double d = (hz - 14_074_000) / 9_000.0;
            _session.AddSweepPoint(new SwrPoint(dipTime, hz, Math.Min(6.2, 1.08 + d * d * 0.9), 10));
        }
        // The motor runs through the dip, overshoots, and is backed up onto it.
        for (int i = 0; i < 260; i++)
        {
            double pos = i <= 200 ? i : 200 - (i - 200) * 50.0 / 59.0;
            double x = (pos - 150) / 22.0;
            double swr = 1.08 + 2.4 * x * x / (1 + 0.25 * x * x);
            _session.Add(new SwrReading(t0.AddSeconds(i * 0.1), 14_074_000, Math.Min(6.2, swr), 10, true));
        }
        _curveMinHz = 14_024_000;
        _curveMaxHz = 14_124_000;
        _lastLive = DateTimeOffset.UtcNow;
        Refresh();
        Status = "Sweep done: 21 of 21 steps measured. Lowest SWR 1.08:1 at 14.0740 MHz. Your frequency, mode and power are back as they were.";
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        _carrier.Stop();
        _toneCts?.Cancel();
        _rig.SwrMeasured -= OnSwrMeasured;
        _tunePoll?.Dispose();
        _tunePoll = null;
        GC.SuppressFinalize(this);
    }
}

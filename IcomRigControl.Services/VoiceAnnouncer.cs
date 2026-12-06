using System.Diagnostics;
using IcomRigControl.RigModel;

namespace IcomRigControl.Services;

/// <summary>
/// Speaks radio state and alerts for hands-free / accessibility use: the current
/// frequency and mode when they change (debounced so it speaks once you stop tuning),
/// an on-demand full status read, and the FCC ID / SWR-trip / new-DXCC alerts.
///
/// Consumes only the Transceiver and an <see cref="ISpeechService"/>, so it sits in
/// the Services layer. Every path is guarded — a TTS failure can never throw back into
/// the Transceiver's event dispatch (CLAUDE.md rule). Utterances are serialized so two
/// announcements don't talk over each other.
/// </summary>
public sealed class VoiceAnnouncer : IDisposable
{
    private readonly Transceiver _rig;
    private readonly ISpeechService _speech;
    private readonly SemaphoreSlim _speakGate = new(1, 1);
    private readonly System.Threading.Timer _debounce;
    private bool _disposed;

    // Settings (updated live from AppSettings via Configure).
    public bool Enabled { get; set; }
    public bool AnnounceFrequency { get; set; } = true;
    public bool AnnounceIdReminder { get; set; } = true;
    public bool AnnounceAlerts { get; set; } = true;

    /// How long tuning must settle before the frequency/mode is spoken.
    private static readonly TimeSpan DebounceDelay = TimeSpan.FromMilliseconds(700);

    public bool SpeechAvailable => _speech.IsAvailable;

    public VoiceAnnouncer(Transceiver rig, ISpeechService speech)
    {
        _rig = rig;
        _speech = speech;
        _debounce = new System.Threading.Timer(_ => SpeakFrequencyAndMode(), null, Timeout.Infinite, Timeout.Infinite);
        _rig.FrequencyChanged += OnFrequencyOrModeChanged;
        _rig.ModeChanged += OnFrequencyOrModeChanged;
    }

    /// Apply the current settings in one call.
    public void Configure(bool enabled, bool frequency, bool idReminder, bool alerts)
    {
        Enabled = enabled;
        AnnounceFrequency = frequency;
        AnnounceIdReminder = idReminder;
        AnnounceAlerts = alerts;
    }

    private void OnFrequencyOrModeChanged(object? sender, long _) => ScheduleFrequencyAnnounce();
    private void OnFrequencyOrModeChanged(object? sender, string _) => ScheduleFrequencyAnnounce();

    private void ScheduleFrequencyAnnounce()
    {
        if (_disposed || !Enabled || !AnnounceFrequency) return;
        try { _debounce.Change(DebounceDelay, Timeout.InfiniteTimeSpan); }
        catch (ObjectDisposedException) { /* shutting down */ }
    }

    private void SpeakFrequencyAndMode()
    {
        if (_disposed || !Enabled || !AnnounceFrequency) return;
        Say(SpeechPhrases.FrequencyAndMode(_rig.FrequencyHz, _rig.Mode));
    }

    /// Speak a full status read on demand (frequency, mode, signal). Ignores the
    /// per-category frequency toggle — this is an explicit request — but honors Enabled.
    public Task AnnounceStatusAsync()
    {
        if (!Enabled) return Task.CompletedTask;
        return SayAsync(SpeechPhrases.Status(_rig.FrequencyHz, _rig.Mode, _rig.SMeterS, _rig.SMeterDbm));
    }

    public void AnnounceIdDue()
    {
        if (Enabled && AnnounceIdReminder) Say(SpeechPhrases.IdReminder());
    }

    public void AnnounceSwrTrip(double swr)
    {
        if (Enabled && AnnounceAlerts) Say(SpeechPhrases.SwrTrip(swr));
    }

    public void AnnounceNewEntity(string entity, string? callsign)
    {
        if (Enabled && AnnounceAlerts) Say(SpeechPhrases.NewEntity(entity, callsign));
    }

    /// <summary>Speak an operator alert-rule line (gated by the alerts flag).</summary>
    public void AnnounceAlert(string text)
    {
        if (Enabled && AnnounceAlerts && !string.IsNullOrWhiteSpace(text)) Say(text);
    }

    // Fire-and-forget speak (for event handlers); never throws.
    private void Say(string text) => _ = SayAsync(text);

    // Serialized speak so announcements don't overlap. Never throws.
    private async Task SayAsync(string text)
    {
        if (_disposed) return;
        try
        {
            await _speakGate.WaitAsync().ConfigureAwait(false);
            try { await _speech.SpeakAsync(text).ConfigureAwait(false); }
            finally { _speakGate.Release(); }
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"VoiceAnnouncer: {ex.Message}");
        }
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        _rig.FrequencyChanged -= OnFrequencyOrModeChanged;
        _rig.ModeChanged -= OnFrequencyOrModeChanged;
        _debounce.Dispose();
        _speakGate.Dispose();
    }
}

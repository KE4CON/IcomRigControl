using IcomRigControl.CivEngine;

namespace IcomRigControl.Services;

/// How well a signal is being copied: its strength against the noise, and how far off center it sits.
public readonly record struct OliviaSignal(bool Copying, double SignalToNoise, double OffsetHz);

/// <summary>
/// Live Olivia / Contestia reader: feeds the radio's receive audio through an
/// <see cref="OliviaReceiver"/> and raises the text. A bad chunk is caught and recorded, never thrown
/// to the capture thread. Receive only; it never touches the radio.
/// </summary>
public sealed class OliviaReceiveService
{
    private readonly IAudioCapture _capture;
    private readonly OliviaProfile _profile;
    private readonly int _sampleRate;
    private readonly object _lock = new();

    private OliviaReceiver? _receiver;
    private OliviaSignal _signal;
    private volatile bool _weakSignals;

    public bool IsReceiving { get; private set; }
    public string? LastError { get; private set; }

    /// Raised with newly decoded text. A '\b' in it takes back the character before.
    public event EventHandler<string>? TextDecoded;

    /// Raised when the signal's strength, offset or copy state changes.
    public event EventHandler<OliviaSignal>? SignalChanged;

    public OliviaReceiveService(IAudioCapture capture, OliviaProfile profile, int sampleRateHz = 44100)
    {
        _capture = capture;
        _profile = profile;
        _sampleRate = sampleRateHz;
    }

    /// Show text at the lowest usable signal. May be changed while receiving.
    public bool WeakSignals { get => _weakSignals; set => _weakSignals = value; }

    public void Start(string? deviceName = null)
    {
        Stop();
        lock (_lock)
        {
            _receiver = new OliviaReceiver(_profile, _sampleRate);
            _signal = default;
        }
        _capture.SamplesCaptured += OnSamplesCaptured;
        _capture.Start(_sampleRate, deviceName);
        IsReceiving = true;
    }

    private void OnSamplesCaptured(object? sender, short[] samples)
    {
        try
        {
            var audio = new float[samples.Length];
            for (int i = 0; i < samples.Length; i++) audio[i] = samples[i] / 32768f;

            string text;
            OliviaSignal signal;
            bool changed;
            lock (_lock)
            {
                if (_receiver is null) return;
                _receiver.Squelch = _weakSignals ? OliviaReceiver.WeakSignalSquelch : OliviaReceiver.NormalSquelch;
                text = _receiver.Feed(audio);
                signal = new OliviaSignal(_receiver.IsCopying, _receiver.SignalToNoise, _receiver.OffsetHz);
                changed = signal != _signal;
                _signal = signal;
            }

            if (changed) SignalChanged?.Invoke(this, signal);
            if (text.Length > 0) TextDecoded?.Invoke(this, text);
        }
        catch (Exception ex)
        {
            LastError = ex.Message;
        }
    }

    public void Stop()
    {
        _capture.SamplesCaptured -= OnSamplesCaptured;
        try { _capture.Stop(); }
        catch (Exception ex) { LastError = ex.Message; }
        lock (_lock) _receiver = null;
        IsReceiving = false;
    }
}

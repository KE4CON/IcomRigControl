using IcomRigControl.CivEngine;

namespace IcomRigControl.Services;

/// <summary>
/// Live receive-audio monitor with a software equalizer and heterodyne notch. Captures the
/// radio's RX audio (IAudioCapture), runs it through an <see cref="RxAudioEqualizer"/>
/// (three EQ bands + a switchable notch), and plays the shaped result to the PC speakers
/// (IAudioStreamOutput). RECEIVE-ONLY — it listens and plays; it never keys the radio and
/// knows nothing about PTT. When auto-notch is on it periodically measures the loudest tone
/// in the passband (DominantTone) and parks the notch there, so a tuning whistle is nulled
/// without the operator hunting for its frequency. Resilient: a bad buffer is caught and
/// recorded, never thrown to the capture thread. Settings can be changed live. See CLAUDE.md
/// RX EQ/notch.
/// </summary>
public sealed class RxAudioProcessorService
{
    private readonly IAudioCapture _capture;
    private readonly IAudioStreamOutput _output;
    private readonly int _sampleRate;
    private readonly object _lock = new();

    private RxAudioEqualizer? _eq;

    // Auto-notch: accumulate ~0.5 s of audio, then re-pick the dominant tone.
    private readonly List<float> _autoBuffer = new();
    private bool _autoNotch;
    private double _lastAutoHz;

    public bool IsRunning { get; private set; }
    public string? LastError { get; private set; }

    /// <summary>The notch frequency currently in use (Hz) — updated live by auto-notch.</summary>
    public double CurrentNotchHz { get { lock (_lock) return _eq?.NotchHz ?? 0; } }

    /// <summary>Raised when auto-notch moves the notch to a newly detected tone (Hz).</summary>
    public event EventHandler<double>? NotchMoved;

    public RxAudioProcessorService(IAudioCapture capture, IAudioStreamOutput output, int sampleRateHz = 44100)
    {
        _capture = capture;
        _output = output;
        _sampleRate = sampleRateHz;
    }

    /// <summary>Start monitoring: capture from <paramref name="inputDevice"/>, play to
    /// <paramref name="outputDevice"/> (null = system default for each).</summary>
    public void Start(RxAudioSettings settings, string? inputDevice = null, string? outputDevice = null)
    {
        Stop();
        lock (_lock)
        {
            _eq = new RxAudioEqualizer(_sampleRate)
            {
                LowGainDb = settings.LowDb,
                MidGainDb = settings.MidDb,
                HighGainDb = settings.HighDb,
                NotchEnabled = settings.NotchEnabled,
                NotchHz = settings.NotchHz,
            };
            _autoNotch = settings.NotchAuto;
            _autoBuffer.Clear();
            _lastAutoHz = 0;
        }
        _output.Start(_sampleRate, outputDevice);
        _capture.SamplesCaptured += OnSamplesCaptured;
        _capture.Start(_sampleRate, inputDevice);
        IsRunning = true;
    }

    /// <summary>Apply changed settings without restarting the audio devices (no click).</summary>
    public void Apply(RxAudioSettings settings)
    {
        lock (_lock)
        {
            if (_eq is null) return;
            _eq.LowGainDb = settings.LowDb;
            _eq.MidGainDb = settings.MidDb;
            _eq.HighGainDb = settings.HighDb;
            _eq.NotchEnabled = settings.NotchEnabled;
            _autoNotch = settings.NotchAuto;
            if (!_autoNotch) _eq.NotchHz = settings.NotchHz;   // manual control when auto is off
        }
    }

    private void OnSamplesCaptured(object? sender, short[] samples)
    {
        try
        {
            var audio = new float[samples.Length];
            for (int i = 0; i < samples.Length; i++) audio[i] = samples[i] / 32768f;

            double? movedTo = null;
            lock (_lock)
            {
                if (_eq is null) return;
                if (_autoNotch && _eq.NotchEnabled) movedTo = UpdateAutoNotch(audio);
                _eq.Process(audio);
            }

            var outPcm = new short[audio.Length];
            for (int i = 0; i < audio.Length; i++)
                outPcm[i] = (short)Math.Clamp((int)(audio[i] * 32767f), short.MinValue, short.MaxValue);
            _output.Write(outPcm);

            if (movedTo is { } hz) NotchMoved?.Invoke(this, hz);
        }
        catch (Exception ex)
        {
            LastError = ex.Message;
        }
    }

    // Collect audio until there's ~0.5 s, then re-pick the dominant tone and (if it moved
    // more than 20 Hz) re-park the notch. Caller holds _lock. Returns the new Hz if moved.
    private double? UpdateAutoNotch(float[] audio)
    {
        _autoBuffer.AddRange(audio);
        int window = _sampleRate / 2;
        if (_autoBuffer.Count < window) return null;

        float[] block = _autoBuffer.ToArray();
        _autoBuffer.Clear();

        double? tone = DominantTone.FindHz(block, _sampleRate);
        if (tone is not { } hz) return null;
        if (Math.Abs(hz - _lastAutoHz) < 20) return null;   // already parked there

        _lastAutoHz = hz;
        _eq!.NotchHz = hz;
        return hz;
    }

    public void Stop()
    {
        _capture.SamplesCaptured -= OnSamplesCaptured;
        try { _capture.Stop(); } catch { }
        try { _output.Stop(); } catch { }
        lock (_lock) { _eq = null; _autoBuffer.Clear(); }
        IsRunning = false;
    }
}

/// <summary>A snapshot of the RX EQ/notch controls, passed to the processor service.</summary>
public readonly record struct RxAudioSettings(
    double LowDb, double MidDb, double HighDb,
    bool NotchEnabled, double NotchHz, bool NotchAuto);

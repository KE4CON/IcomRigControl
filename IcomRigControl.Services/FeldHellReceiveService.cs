using IcomRigControl.CivEngine;

namespace IcomRigControl.Services;

/// <summary>
/// Live Feld-Hell receiver: runs an IAudioCapture on the radio's RX audio and feeds it to a
/// <see cref="FeldHellReceiver"/>, raising <see cref="PixelsDecoded"/> with each batch of
/// AGC-normalized pixel intensities so the UI can scroll them into a 14-row raster the operator
/// reads by eye. Feld-Hell has no sync and no character decoder, so there is nothing to "lock" —
/// the service just streams pixels continuously while running. Resilient: capture-thread errors
/// are recorded, never thrown. Receive-only — it never touches the Transceiver. See CLAUDE.md
/// Feld Hell.
/// </summary>
public class FeldHellReceiveService
{
    private readonly IAudioCapture _capture;
    private readonly FeldHellProfile _profile;
    private readonly int _sampleRate;
    private FeldHellReceiver? _receiver;
    private readonly object _lock = new();

    public bool IsReceiving { get; private set; }
    public string? LastError { get; private set; }

    /// Raised with each batch of pixel intensities (0..1, one per 1/245 s pixel), row 0 = bottom.
    public event EventHandler<IReadOnlyList<double>>? PixelsDecoded;

    /// Raised when the "signal present" hint changes (a clear tone appeared / went away).
    public event EventHandler<bool>? SignalPresentChanged;

    private bool _lastSignalPresent;

    public FeldHellReceiveService(IAudioCapture capture, FeldHellProfile profile, int sampleRateHz = 44100)
    {
        _capture = capture;
        _profile = profile;
        _sampleRate = sampleRateHz;
    }

    public void Start(string? deviceName = null)
    {
        Stop();
        lock (_lock)
        {
            _receiver = new FeldHellReceiver(_profile, _sampleRate);
            _lastSignalPresent = false;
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

            IReadOnlyList<double> pixels;
            bool present;
            lock (_lock)
            {
                if (_receiver is null) return;
                pixels = _receiver.Feed(audio);
                present = _receiver.SignalPresent;
            }

            if (pixels.Count > 0) PixelsDecoded?.Invoke(this, pixels);
            if (present != _lastSignalPresent)
            {
                _lastSignalPresent = present;
                SignalPresentChanged?.Invoke(this, present);
            }
        }
        catch (Exception ex)
        {
            LastError = ex.Message; // never throw back into the capture thread
        }
    }

    public void Stop()
    {
        _capture.SamplesCaptured -= OnSamplesCaptured;
        try { _capture.Stop(); } catch { }
        lock (_lock) { _receiver = null; }
        IsReceiving = false;
    }
}

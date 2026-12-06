using IcomRigControl.CivEngine;

namespace IcomRigControl.Services;

/// <summary>
/// Live MT63 reader: runs an IAudioCapture on the radio's receive audio and feeds it straight
/// through a streaming <see cref="Mt63Receiver"/> (blind acquisition + the matched DBPSK/Walsh
/// decode), raising decoded text as it arrives. It also surfaces whether the receiver has locked
/// and the measured carrier offset, so the UI can show a lock indicator and a tuning hint.
/// Resilient: a bad chunk is caught and recorded, never thrown to the capture thread. Receive-only
/// — it never touches the Transceiver. See CLAUDE.md MT63.
/// </summary>
public class Mt63ReceiveService
{
    private readonly IAudioCapture _capture;
    private readonly Mt63Profile _profile;
    private readonly int _sampleRate;
    private readonly object _lock = new();

    private Mt63Receiver? _receiver;
    private bool _lastLocked;

    public bool IsReceiving { get; private set; }
    public string? LastError { get; private set; }

    /// Raised with each newly decoded run of printable text.
    public event EventHandler<string>? TextDecoded;

    /// Raised when the receiver's lock state changes (true = locked onto a signal).
    public event EventHandler<bool>? LockChanged;

    /// Raised while locked with the measured carrier offset (Hz) from the nominal center.
    public event EventHandler<double>? CarrierOffsetMeasured;

    public Mt63ReceiveService(IAudioCapture capture, Mt63Profile profile, int sampleRateHz = 44100)
    {
        _capture = capture;
        _profile = profile;
        _sampleRate = sampleRateHz;
    }

    public void Start(string? deviceName = null)
    {
        Stop();
        lock (_lock) { _receiver = new Mt63Receiver(_profile, _sampleRate); _lastLocked = false; }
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

            string decoded;
            bool locked;
            double offset;
            lock (_lock)
            {
                if (_receiver is null) return;
                decoded = _receiver.Feed(audio);
                locked = _receiver.IsLocked;
                offset = _receiver.CarrierOffsetHz;
            }

            if (locked != _lastLocked)
            {
                _lastLocked = locked;
                LockChanged?.Invoke(this, locked);
            }
            if (decoded.Length > 0) TextDecoded?.Invoke(this, decoded);
            if (locked) CarrierOffsetMeasured?.Invoke(this, offset);
        }
        catch (Exception ex)
        {
            LastError = ex.Message;
        }
    }

    public void Stop()
    {
        _capture.SamplesCaptured -= OnSamplesCaptured;
        try { _capture.Stop(); } catch { }
        lock (_lock) _receiver = null;
        IsReceiving = false;
    }
}

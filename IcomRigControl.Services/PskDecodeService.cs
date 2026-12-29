using IcomRigControl.CivEngine;

namespace IcomRigControl.Services;

/// <summary>
/// Live PSK31 reader: runs an IAudioCapture on the radio's receive audio and feeds it
/// straight through a streaming PskDecoder (BPSK demod + AFC + Varicode), raising
/// decoded text as it arrives. It also surfaces the AFC's current carrier-offset
/// estimate so the UI can show a "you're tuned N Hz off" hint. Resilient: a bad chunk
/// is caught and recorded, never thrown to the capture thread. See CLAUDE.md PSK31.
/// </summary>
public class PskDecodeService
{
    private readonly IAudioCapture _capture;
    private readonly PskProfile _profile;
    private readonly int _sampleRate;
    private readonly object _lock = new();

    private PskDecoder? _decoder;

    public bool IsReceiving { get; private set; }
    public string? LastError { get; private set; }

    public event EventHandler<string>? TextDecoded;

    /// Raised periodically with the AFC's estimated carrier offset (Hz) from the
    /// nominal center — a live tuning aid.
    public event EventHandler<double>? CarrierOffsetMeasured;

    /// False while there is nothing but noise, when the offset means nothing.
    public bool HearsSignal { get; private set; }

    public PskDecodeService(IAudioCapture capture, PskProfile? profile = null, int sampleRateHz = 44100)
    {
        _capture = capture;
        _profile = profile ?? PskProfile.Bpsk31;
        _sampleRate = sampleRateHz;
    }

    public void Start(string? deviceName = null)
    {
        Stop();
        lock (_lock) _decoder = new PskDecoder(_profile, _sampleRate, afc: true);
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
            double offset;
            lock (_lock)
            {
                if (_decoder is null) return;
                decoded = _decoder.Feed(audio);
                offset = _decoder.CarrierOffsetHz;
                HearsSignal = _decoder.HearsSignal;
            }
            if (decoded.Length > 0) TextDecoded?.Invoke(this, decoded);
            CarrierOffsetMeasured?.Invoke(this, offset);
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
        lock (_lock) _decoder = null;
        IsReceiving = false;
    }
}

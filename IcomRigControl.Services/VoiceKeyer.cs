using IcomRigControl.RigModel;

namespace IcomRigControl.Services;

/// <summary>
/// One saved voice-keyer message: a friendly name and the WAV file that holds the
/// recorded audio. Persisted in <see cref="AppSettings.VoiceKeyerMessages"/>.
/// </summary>
public record VoiceKeyerMessage(string Name, string FilePath);

/// <summary>The outcome of trying to send a voice-keyer message.</summary>
public enum VoiceKeyerResult
{
    Sent,
    /// Another transmission is already in flight.
    Busy,
    /// Receive-Only / TX-Inhibit is on, so nothing was keyed.
    Inhibited,
    /// The recording file is missing or empty.
    NoRecording,
    /// Reading or playing the file failed.
    Error,
}

/// <summary>
/// A software voice keyer: records short spoken messages (CQ, your call, a contest
/// exchange, "73", …) to WAV files on the PC, then transmits any of them with one click
/// by playing the recording into the radio's transmit audio. Unlike the radio's own
/// handful of built-in voice memories (CI-V command 0x28, in the Keyer window) this has
/// no slot limit and the messages are portable files.
///
/// All transmitting goes through <see cref="AudioTransmitter"/>, so Receive-Only /
/// TX-Inhibit and the SWR guard still gate every keying, and PTT is always released.
/// Recording uses an injected <see cref="IAudioCapture"/> (the operator's microphone or
/// the rig's monitor), the same capture interface the rest of the app uses. Layer 3:
/// consumes only RigModel + the audio interfaces. See CLAUDE.md Voice Keyer.
/// </summary>
public sealed class VoiceKeyer : IDisposable
{
    /// The sample rate messages are recorded and transmitted at.
    public const int SampleRateHz = 44100;

    private readonly Transceiver _transceiver;
    private readonly AudioTransmitter _transmitter;
    private readonly Func<IAudioCapture> _captureFactory;

    private IAudioCapture? _capture;
    private WavWriter? _writer;
    private readonly object _recordLock = new();

    public VoiceKeyer(Transceiver transceiver, IAudioPlayer player, Func<IAudioCapture> captureFactory)
    {
        _transceiver = transceiver;
        _transmitter = new AudioTransmitter(transceiver, player);
        _captureFactory = captureFactory;
    }

    public bool IsRecording { get; private set; }

    /// <summary>
    /// Transmits a recorded message: reads its WAV, keys PTT (honoring TX-Inhibit),
    /// plays the audio scaled by <paramref name="driveGain"/> (the shared ALC/drive
    /// calibration), then releases PTT. Never throws — problems come back as a result.
    /// </summary>
    public async Task<VoiceKeyerResult> SendAsync(
        VoiceKeyerMessage message, double driveGain = 1.0, string? txAudioDevice = null)
    {
        if (_transceiver.TransmitInhibited) return VoiceKeyerResult.Inhibited;

        WavAudio.Pcm pcm;
        try
        {
            if (string.IsNullOrWhiteSpace(message.FilePath) || !File.Exists(message.FilePath))
                return VoiceKeyerResult.NoRecording;
            pcm = WavAudio.ReadPcm16Mono(message.FilePath);
            if (pcm.Samples.Length == 0) return VoiceKeyerResult.NoRecording;
        }
        catch
        {
            return VoiceKeyerResult.Error;
        }

        try
        {
            _transmitter.Gain = driveGain;
            bool sent = await _transmitter.TransmitAsync(pcm.Samples, pcm.SampleRateHz, txAudioDevice);
            // TransmitAsync returns false only when a send is already in flight; an
            // inhibited radio is caught above, so false here means Busy.
            return sent ? VoiceKeyerResult.Sent : VoiceKeyerResult.Busy;
        }
        catch
        {
            return VoiceKeyerResult.Error;
        }
    }

    /// <summary>
    /// Starts recording from the capture device into <paramref name="path"/>. Returns
    /// false if a recording is already running or the device can't be opened (never
    /// throws). Call <see cref="StopRecording"/> to finish and close the file.
    /// </summary>
    public bool StartRecording(string path, string? captureDevice = null)
    {
        lock (_recordLock)
        {
            if (IsRecording) return false;
            try
            {
                var dir = Path.GetDirectoryName(path);
                if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
                _writer = new WavWriter(path, SampleRateHz);
                _capture = _captureFactory();
                _capture.SamplesCaptured += OnSamples;
                _capture.Start(SampleRateHz, captureDevice);
                IsRecording = true;
                return true;
            }
            catch
            {
                CleanUpRecording();
                return false;
            }
        }
    }

    /// Stops the current recording and closes the WAV. Returns the finished file path,
    /// or null if nothing was recording. Never throws.
    public string? StopRecording()
    {
        lock (_recordLock)
        {
            if (!IsRecording) return null;
            string? path = _writer?.Path;
            CleanUpRecording();
            return path;
        }
    }

    private void OnSamples(object? sender, short[] samples)
    {
        // The writer is single-threaded-safe for our purpose (one capture thread); guard
        // against a late buffer arriving during stop.
        try { _writer?.Write(samples); }
        catch { /* a write failure must never crash the capture thread */ }
    }

    private void CleanUpRecording()
    {
        IsRecording = false;
        if (_capture is not null)
        {
            _capture.SamplesCaptured -= OnSamples;
            try { _capture.Stop(); } catch { /* ignore */ }
            _capture = null;
        }
        try { _writer?.Close(); } catch { /* ignore */ }
        _writer = null;
    }

    public void Dispose() => StopRecording();
}

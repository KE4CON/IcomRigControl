using IcomRigControl.RigModel;

namespace IcomRigControl.Services;

/// <summary>
/// The safe primitive for transmitting generated audio (RTTY, and anything else that
/// keys the radio and plays a tone into its transmit-audio input): acquire a gate so
/// two sends can't overlap, key PTT (which itself honors TransmitInhibited), let the
/// radio settle, play the audio, then ALWAYS release PTT via try/finally — leaving the
/// transmitter stuck on is the real hazard this class exists to prevent. Mirrors the
/// APRS beacon's transmit discipline, generalized. See CLAUDE.md digital-mode TX.
/// </summary>
public sealed class AudioTransmitter
{
    private readonly Transceiver _transceiver;
    private readonly IAudioPlayer _player;
    private readonly SemaphoreSlim _gate = new(1, 1);

    public AudioTransmitter(Transceiver transceiver, IAudioPlayer player)
    {
        _transceiver = transceiver;
        _player = player;
    }

    /// <summary>
    /// TX-audio drive gain (0.0-1.0) applied to every buffer before it is played, so the
    /// in-app digital modes share one calibrated drive level. 1.0 = no reduction (default).
    /// Set from AppSettings.TxDriveGain, or by the auto-drive/ALC calibrator while it searches.
    /// Lowering this lowers the audio fed to the radio, which lowers its ALC action — the whole
    /// point of ALC calibration. Clamped to [0, 1]; ALC remains a read-only meter.
    /// </summary>
    public double Gain
    {
        get => _gain;
        set => _gain = value < 0 ? 0 : value > 1 ? 1 : value;
    }
    private double _gain = 1.0;

    /// Keys the radio, plays <paramref name="audio"/> (scaled by <see cref="Gain"/>), and
    /// releases PTT. Returns false if another transmission is already in flight (the
    /// re-entrancy guard). Canceling <paramref name="stop"/> ends the audio early and unkeys; the
    /// call then still returns true.
    public async Task<bool> TransmitAsync(float[] audio, int sampleRateHz,
        string? audioDeviceName = null, int pttSettleMilliseconds = 300, CancellationToken stop = default)
    {
        if (!await _gate.WaitAsync(0)) return false;
        try
        {
            try
            {
                await _transceiver.SetPttAsync(true); // no-op if TransmitInhibited
                await Task.Delay(pttSettleMilliseconds);
                if (!stop.IsCancellationRequested) await PlayAsync(ApplyGain(audio), sampleRateHz, audioDeviceName, stop);
            }
            finally
            {
                await _transceiver.SetPttAsync(false); // always release
            }
            return true;
        }
        finally
        {
            _gate.Release();
        }
    }

    private async Task PlayAsync(float[] audio, int sampleRateHz, string? deviceName, CancellationToken stop)
    {
        Task playing = _player.PlayAsync(audio, sampleRateHz, deviceName);
        if (stop.CanBeCanceled)
        {
            await Task.WhenAny(playing, Task.Delay(Timeout.Infinite, stop));
            // A player that is still opening its device ignores a stop, so ask until it has ended.
            while (stop.IsCancellationRequested && !playing.IsCompleted)
            {
                _player.Stop();
                await Task.WhenAny(playing, Task.Delay(100, CancellationToken.None));
            }
        }
        await playing;
    }

    /// Returns <paramref name="audio"/> scaled by the current <see cref="Gain"/>. At gain 1.0
    /// the input is returned unchanged (no allocation), so the pre-calibration path is untouched.
    private float[] ApplyGain(float[] audio)
    {
        double g = _gain;
        if (g >= 1.0) return audio;
        var scaled = new float[audio.Length];
        for (int i = 0; i < audio.Length; i++) scaled[i] = (float)(audio[i] * g);
        return scaled;
    }
}

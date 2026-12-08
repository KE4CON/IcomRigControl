namespace IcomRigControl.Services;

/// <summary>
/// Transcribes a per-QSO audio clip to text. It reads the WAV, resamples it to the
/// 16 kHz Whisper needs, and hands the samples to an <see cref="ITranscriber"/>. The
/// transcriber is injected so this orchestration is unit-testable with a fake (no
/// native libraries, no model download, deterministic).
///
/// RESILIENCE (backup-of-record discipline): every path is wrapped so this NEVER
/// throws. A clip that can't be read, resampled, or transcribed simply yields null —
/// transcription is a bonus annotation and must never disturb the log. See CLAUDE.md
/// per-QSO transcription.
/// </summary>
public class TranscriptionService
{
    /// Whisper only accepts 16 kHz audio.
    public const int WhisperSampleRateHz = 16000;

    private readonly ITranscriber _transcriber;

    public TranscriptionService(ITranscriber transcriber)
    {
        _transcriber = transcriber ?? throw new ArgumentNullException(nameof(transcriber));
    }

    /// <summary>
    /// Transcribes the WAV at <paramref name="wavPath"/>. Returns the trimmed
    /// transcript text, or null if the file is missing/empty/unreadable or the
    /// transcriber produced nothing. Never throws.
    /// </summary>
    public async Task<string?> TranscribeFileAsync(string? wavPath, CancellationToken ct = default)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(wavPath) || !File.Exists(wavPath)) return null;

            WavAudio.Pcm pcm = WavAudio.ReadPcm16Mono(wavPath);
            float[] samples16k = AudioResampler.Resample(pcm.Samples, pcm.SampleRateHz, WhisperSampleRateHz);
            if (samples16k.Length == 0) return null;

            string? text = await _transcriber.TranscribeAsync(samples16k, ct).ConfigureAwait(false);
            return string.IsNullOrWhiteSpace(text) ? null : text!.Trim();
        }
        catch
        {
            return null; // never let a transcription failure escape toward the log path
        }
    }
}

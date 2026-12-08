namespace IcomRigControl.Services;

/// <summary>
/// Turns 16 kHz mono audio samples into text. The real implementation
/// (<see cref="WhisperTranscriber"/>) runs Whisper offline; tests inject a fake so
/// the orchestration in <see cref="TranscriptionService"/> is deterministic without
/// native libraries or a model download. Implementations must be resilient: return
/// null (never throw) when transcription can't happen, because a failed transcript
/// must never affect logging. See CLAUDE.md per-QSO transcription.
/// </summary>
public interface ITranscriber
{
    /// Transcribes 16 kHz mono float samples (range [-1, 1]) to text, or null if
    /// transcription is unavailable (no model) or produced nothing. Never throws.
    Task<string?> TranscribeAsync(float[] samples16kMono, CancellationToken ct = default);
}

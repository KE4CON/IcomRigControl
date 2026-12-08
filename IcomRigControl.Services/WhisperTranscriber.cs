using Whisper.net;

namespace IcomRigControl.Services;

/// <summary>
/// The real <see cref="ITranscriber"/>: runs Whisper offline on the local machine via
/// Whisper.net. Loads the ggml model once (lazily, from <see cref="WhisperModelStore"/>)
/// and reuses it; a fresh processor is built per clip. Transcriptions are serialized
/// (one at a time) because Whisper is CPU-heavy and a processor isn't reentrant.
///
/// Fully managed + the Whisper.net CPU runtime, so it runs on Windows, macOS, Linux,
/// and the Pi. Resilient: if the model can't be obtained or Whisper fails, it returns
/// null and marks itself unavailable (so it won't retry a hopeless model download every
/// QSO) — a transcript must never affect logging. Not unit-tested in CI (needs native
/// libs + a model + is non-deterministic); the orchestration is tested via a fake
/// transcriber against <see cref="TranscriptionService"/>. See CLAUDE.md per-QSO
/// transcription.
/// </summary>
public sealed class WhisperTranscriber : ITranscriber, IAsyncDisposable
{
    private readonly WhisperModelStore _models;
    private readonly string _language;
    private readonly SemaphoreSlim _gate = new(1, 1);
    private WhisperFactory? _factory;
    private bool _unavailable;

    /// <param name="models">Where the model lives (defaults to the standard store).</param>
    /// <param name="language">Whisper decode language; "en" forces English (best for
    /// English voice + callsigns), "auto" lets Whisper detect.</param>
    public WhisperTranscriber(WhisperModelStore? models = null, string language = "en")
    {
        _models = models ?? new WhisperModelStore();
        _language = string.IsNullOrWhiteSpace(language) ? "auto" : language;
    }

    public async Task<string?> TranscribeAsync(float[] samples16kMono, CancellationToken ct = default)
    {
        if (samples16kMono is null || samples16kMono.Length == 0) return null;

        await _gate.WaitAsync(ct).ConfigureAwait(false);
        try
        {
            WhisperFactory? factory = await EnsureFactoryAsync(ct).ConfigureAwait(false);
            if (factory is null) return null;

            // Whisper only accepts a 16 kHz WAV stream — build one in memory.
            byte[] wav = WavWriter.BuildWavBytes(
                WavAudio.ToPcm16(samples16kMono), TranscriptionService.WhisperSampleRateHz);
            using var ms = new MemoryStream(wav);
            using var processor = factory.CreateBuilder().WithLanguage(_language).Build();

            var sb = new System.Text.StringBuilder();
            // .WithCancellation keeps cancellation independent of ProcessAsync's own
            // signature (it yields SegmentData with a .Text field).
            await foreach (var seg in processor.ProcessAsync(ms).WithCancellation(ct).ConfigureAwait(false))
                sb.Append(seg.Text);
            return sb.ToString().Trim();
        }
        catch
        {
            return null;
        }
        finally
        {
            _gate.Release();
        }
    }

    private async Task<WhisperFactory?> EnsureFactoryAsync(CancellationToken ct)
    {
        if (_factory != null) return _factory;
        if (_unavailable) return null;

        string? path = await _models.EnsureModelAsync(ct).ConfigureAwait(false);
        if (path is null) { _unavailable = true; return null; }

        try
        {
            _factory = WhisperFactory.FromPath(path);
            return _factory;
        }
        catch
        {
            _unavailable = true;
            return null;
        }
    }

    public ValueTask DisposeAsync()
    {
        _factory?.Dispose();
        _gate.Dispose();
        return ValueTask.CompletedTask;
    }
}

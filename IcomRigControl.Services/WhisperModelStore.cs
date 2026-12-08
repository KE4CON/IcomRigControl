using Whisper.net.Ggml;

namespace IcomRigControl.Services;

/// <summary>
/// Finds (and, best-effort, downloads) the Whisper speech-to-text model used for
/// per-QSO transcription. Mirrors the cty.dat / MASTER.SCP / TLE pattern: the model
/// is cached under Documents/IcomRigControl/models, downloaded once on first use if
/// absent, and if the download can't happen (offline, blocked) the operator can drop
/// the .bin there by hand. Never throws — a missing model just means "no transcript",
/// which must never affect logging. Pure .NET + Whisper.net, so it runs on Windows,
/// macOS, Linux, and the Pi. See CLAUDE.md per-QSO transcription.
/// </summary>
public class WhisperModelStore
{
    // Multilingual "base" model (~142 MB). The Whisper.net README only documents
    // GgmlType.Base, so we use it rather than guessing an English-only member name.
    private const GgmlType Model = GgmlType.Base;
    private const string ModelFileName = "ggml-base.bin";

    private readonly string _dir;

    public WhisperModelStore(string? directory = null)
    {
        _dir = directory ?? Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
            "IcomRigControl", "models");
    }

    /// The folder the model lives in (shown in the UI so the operator can drop a
    /// model file there by hand).
    public string ModelDirectory => _dir;

    /// The full path the model file would have (whether or not it exists yet).
    public string ModelPath => Path.Combine(_dir, ModelFileName);

    /// The model path if the file already exists on disk, else null. Cheap, no I/O
    /// beyond a File.Exists — safe to call on the UI thread.
    public string? ExistingModelPath()
    {
        try { return File.Exists(ModelPath) ? ModelPath : null; }
        catch { return null; }
    }

    /// <summary>
    /// Returns the model path, downloading the model first if it isn't present.
    /// Best-effort: returns null (never throws) if the download fails for any reason,
    /// so the caller falls back to "no transcript" and the operator can install the
    /// file manually. A partial download is written to a temp file and moved into
    /// place only on success, so a failed download never leaves a corrupt model.
    /// </summary>
    public async Task<string?> EnsureModelAsync(CancellationToken ct = default)
    {
        try
        {
            if (File.Exists(ModelPath)) return ModelPath;
            Directory.CreateDirectory(_dir);

            string tmp = ModelPath + ".part";
            await using (var modelStream = await WhisperGgmlDownloader.Default
                             .GetGgmlModelAsync(Model).ConfigureAwait(false))
            await using (var file = File.Create(tmp))
            {
                await modelStream.CopyToAsync(file, ct).ConfigureAwait(false);
            }

            // Atomic move into place (overwrite a stale .part-less file if racing).
            File.Move(tmp, ModelPath, overwrite: true);
            return ModelPath;
        }
        catch
        {
            TryDeletePartial();
            return null;
        }
    }

    private void TryDeletePartial()
    {
        try
        {
            string tmp = ModelPath + ".part";
            if (File.Exists(tmp)) File.Delete(tmp);
        }
        catch { /* best-effort cleanup */ }
    }
}

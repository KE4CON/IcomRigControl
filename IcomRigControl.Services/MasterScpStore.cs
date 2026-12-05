namespace IcomRigControl.Services;

/// <summary>
/// The outcome of loading or downloading a MASTER.SCP super-check-partial list.
/// </summary>
public sealed record MasterScpLoadResult(
    bool Success,
    int CallCount,
    string Message)
{
    public static MasterScpLoadResult Fail(string message) => new(false, 0, message);
}

/// <summary>
/// Holds the optional MASTER.SCP master callsign list used to enrich
/// super-check-partial suggestions (see <see cref="SuperCheckPartial"/>). SCP works
/// without this — it can suggest from the operator's own log alone — but the master
/// list adds the tens of thousands of active contest callsigns, which is what makes
/// the feature genuinely useful on the first contact of a contest.
///
/// MASTER.SCP is a plain text file, one callsign per line (the format published at
/// supercheckpartial.com and bundled with N1MM+/WriteLog). Blank lines and comment
/// lines beginning with '#' or '//' are ignored; everything else is trimmed and
/// uppercased. Parsing never throws.
///
/// The IMPORT path (load a file already on disk) is the primary, fully-verifiable
/// path. The DOWNLOAD path is best-effort and falls back to a "download it by hand"
/// message, mirroring <see cref="CtyService"/>.
/// </summary>
public sealed class MasterScpStore
{
    /// The canonical public source, documented in the UI and User Manual.
    public const string SupercheckPartialUrl = "https://www.supercheckpartial.com/MASTER.SCP";

    private readonly string _cachePath;
    private readonly Func<HttpClient>? _httpFactory;
    private string[] _calls = Array.Empty<string>();

    /// <param name="cachePath">Where the imported/downloaded MASTER.SCP is cached.
    /// Defaults to Documents/IcomRigControl/MASTER.SCP.</param>
    /// <param name="httpFactory">Factory for the HttpClient used by downloads; injected
    /// for testing. Null uses a default client.</param>
    public MasterScpStore(string? cachePath = null, Func<HttpClient>? httpFactory = null)
    {
        _cachePath = cachePath ?? Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
            "IcomRigControl", "MASTER.SCP");
        _httpFactory = httpFactory;
    }

    /// The path MASTER.SCP is cached at (and loaded from on startup).
    public string CachePath => _cachePath;

    /// True if a cached master list exists.
    public bool HasCachedFile => File.Exists(_cachePath);

    /// The loaded master callsigns (uppercased, de-duplicated). Empty until a file is loaded.
    public IReadOnlyList<string> Calls => _calls;

    /// <summary>Parse a MASTER.SCP text blob into a de-duplicated, uppercased call list.
    /// Pure and static so it can be unit tested without the filesystem.</summary>
    public static IReadOnlyList<string> Parse(string text)
    {
        if (string.IsNullOrEmpty(text)) return Array.Empty<string>();

        var seen = new HashSet<string>(StringComparer.Ordinal);
        var calls = new List<string>();
        foreach (string rawLine in text.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n'))
        {
            string line = rawLine.Trim();
            if (line.Length == 0) continue;
            if (line.StartsWith('#') || line.StartsWith("//")) continue;
            // A MASTER.SCP line is a single callsign token; defensively take the first
            // whitespace-separated token in case a file carries trailing annotations.
            string call = line.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)[0]
                .ToUpperInvariant();
            if (seen.Add(call)) calls.Add(call);
        }
        return calls;
    }

    /// <summary>Load a MASTER.SCP file from disk and make it the active list. Never throws.</summary>
    public MasterScpLoadResult LoadFromFile(string path)
    {
        string text;
        try
        {
            text = File.ReadAllText(path);
        }
        catch (Exception ex)
        {
            return MasterScpLoadResult.Fail($"Could not read the file: {ex.Message}");
        }
        return Apply(text);
    }

    /// <summary>Load the cached list (if any) on startup; quiet failure when there's none.</summary>
    public MasterScpLoadResult LoadCachedIfPresent()
    {
        if (!HasCachedFile)
            return MasterScpLoadResult.Fail("No cached master list — SCP will use your log only.");
        return LoadFromFile(_cachePath);
    }

    /// <summary>Import a MASTER.SCP the operator supplies: cache it so it persists, then load.</summary>
    public MasterScpLoadResult Import(string sourcePath)
    {
        try
        {
            string? dir = Path.GetDirectoryName(_cachePath);
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
            if (!string.Equals(Path.GetFullPath(sourcePath), Path.GetFullPath(_cachePath),
                    StringComparison.OrdinalIgnoreCase))
            {
                File.Copy(sourcePath, _cachePath, overwrite: true);
            }
        }
        catch (Exception ex)
        {
            MasterScpLoadResult direct = LoadFromFile(sourcePath);
            return direct with
            {
                Message = direct.Success
                    ? direct.Message + $" (note: couldn't cache it — {ex.Message})"
                    : direct.Message
            };
        }
        return LoadFromFile(_cachePath);
    }

    /// <summary>Best-effort download of the latest MASTER.SCP. Caches and loads it on
    /// success; otherwise returns a "download it by hand" message. Never throws.</summary>
    public async Task<MasterScpLoadResult> DownloadLatestAsync(CancellationToken ct = default)
    {
        HttpClient client = _httpFactory?.Invoke() ?? CreateDefaultClient();
        bool ownsClient = _httpFactory is null;
        try
        {
            string text = await client.GetStringAsync(SupercheckPartialUrl, ct).ConfigureAwait(false);
            if (text.Length < 100)
                return MasterScpLoadResult.Fail("The downloaded file didn't look like a master list.");

            try
            {
                string? dir = Path.GetDirectoryName(_cachePath);
                if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
                await File.WriteAllTextAsync(_cachePath, text, ct).ConfigureAwait(false);
            }
            catch { /* loaded in-memory below even if caching failed */ }

            MasterScpLoadResult applied = Apply(text);
            return applied with { Message = applied.Message + " (downloaded)" };
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            return MasterScpLoadResult.Fail("Download canceled.");
        }
        catch (Exception ex)
        {
            return MasterScpLoadResult.Fail(
                $"Couldn't download the master list ({ex.Message}). " +
                $"Download MASTER.SCP by hand from {SupercheckPartialUrl} and use Import.");
        }
        finally
        {
            if (ownsClient) client.Dispose();
        }
    }

    private static HttpClient CreateDefaultClient()
    {
        var client = new HttpClient { Timeout = TimeSpan.FromSeconds(30) };
        client.DefaultRequestHeaders.UserAgent.ParseAdd("Mozilla/5.0 (compatible; IcomRigControl)");
        return client;
    }

    private MasterScpLoadResult Apply(string text)
    {
        var calls = Parse(text);
        if (calls.Count == 0)
            return new MasterScpLoadResult(false, 0,
                "That file had no callsigns — is it really a MASTER.SCP?");
        _calls = calls.ToArray();
        return new MasterScpLoadResult(true, _calls.Length,
            $"Loaded {_calls.Length:N0} master callsigns for super-check-partial.");
    }
}

namespace IcomRigControl.Services;

/// <summary>
/// The outcome of loading or downloading a cty.dat country file.
/// </summary>
public sealed record CtyLoadResult(
    bool Success,
    int EntityCount,
    int PrefixCount,
    int ExactCount,
    string Message,
    IReadOnlyList<string> Warnings)
{
    public static CtyLoadResult Fail(string message) =>
        new(false, 0, 0, 0, message, Array.Empty<string>());
}

/// <summary>
/// Manages the full-DXCC cty.dat country file: importing one the operator supplies,
/// caching it so it survives restarts, loading it into <see cref="DxccResolver"/> on
/// startup, and a best-effort download of the latest file.
///
/// The IMPORT path (load a file already on disk) is the primary, fully-verifiable
/// path: get cty.dat from country-files.com or N1MM, then Import it here. The
/// DOWNLOAD path is best-effort — some hosts refuse automated requests — and always
/// falls back to telling the operator to download the file by hand.
/// </summary>
public sealed class CtyService
{
    /// Public source pages the operator can get cty.dat from by hand (documented in
    /// the UI and User Manual). The AD1C file at country-files.com is the canonical
    /// one; N1MM redistributes the same data.
    public const string CountryFilesUrl = "https://www.country-files.com/cty/cty.dat";
    public const string N1mmUrl = "https://www.country-files.com/contest/n1mm/cty.dat";

    private readonly string _cachePath;
    private readonly Func<HttpClient>? _httpFactory;

    /// <param name="cachePath">Where the imported/downloaded cty.dat is cached. Defaults
    /// to Documents/IcomRigControl/cty.dat.</param>
    /// <param name="httpFactory">Factory for the HttpClient used by downloads; injected
    /// for testing. Null uses a default client.</param>
    public CtyService(string? cachePath = null, Func<HttpClient>? httpFactory = null)
    {
        _cachePath = cachePath ?? Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
            "IcomRigControl", "cty.dat");
        _httpFactory = httpFactory;
    }

    /// The path cty.dat is cached at (and loaded from on startup).
    public string CachePath => _cachePath;

    /// True if a cached country file exists.
    public bool HasCachedFile => File.Exists(_cachePath);

    /// <summary>
    /// Parse a cty.dat file from disk and, on success, make it the active country file
    /// for all DXCC resolution. Never throws.
    /// </summary>
    public CtyLoadResult LoadFromFile(string path)
    {
        string text;
        try
        {
            text = File.ReadAllText(path);
        }
        catch (Exception ex)
        {
            return CtyLoadResult.Fail($"Could not read the file: {ex.Message}");
        }
        return Apply(text);
    }

    /// <summary>
    /// Load the cached country file (if any) into DxccResolver on startup. Returns a
    /// failure result (without an error popup's worth of noise) when there's no cache.
    /// </summary>
    public CtyLoadResult LoadCachedIfPresent()
    {
        if (!HasCachedFile)
            return CtyLoadResult.Fail("No cached country file. Using the built-in list.");
        return LoadFromFile(_cachePath);
    }

    /// <summary>
    /// Import a cty.dat the operator supplies: copy it into the cache so it persists,
    /// then load it. If the source already IS the cache path, just load it.
    /// </summary>
    public CtyLoadResult Import(string sourcePath)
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
            // Couldn't cache it, but we can still load directly from the source.
            CtyLoadResult direct = LoadFromFile(sourcePath);
            return direct with
            {
                Message = direct.Success
                    ? direct.Message + $" (note: couldn't cache it — {ex.Message})"
                    : direct.Message
            };
        }
        return LoadFromFile(_cachePath);
    }

    /// <summary>
    /// Best-effort download of the latest cty.dat. Tries each candidate URL in turn
    /// with a browser-like User-Agent; on the first that returns a plausible country
    /// file, caches and loads it. On failure, returns a result whose Message tells the
    /// operator to download it by hand and Import it. Never throws.
    /// </summary>
    public async Task<CtyLoadResult> DownloadLatestAsync(CancellationToken ct = default)
    {
        string[] urls = [CountryFilesUrl, N1mmUrl];
        var attemptNotes = new List<string>();

        HttpClient client = _httpFactory?.Invoke() ?? CreateDefaultClient();
        bool ownsClient = _httpFactory is null;
        try
        {
            foreach (string url in urls)
            {
                try
                {
                    string text = await client.GetStringAsync(url, ct).ConfigureAwait(false);
                    // A real cty.dat is large and contains the US record; guard against
                    // an HTML error page sneaking through with a 200.
                    if (text.Length < 1000 || !text.Contains(':'))
                    {
                        attemptNotes.Add($"{url}: response didn't look like a country file.");
                        continue;
                    }

                    try
                    {
                        string? dir = Path.GetDirectoryName(_cachePath);
                        if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
                        await File.WriteAllTextAsync(_cachePath, text, ct).ConfigureAwait(false);
                    }
                    catch (Exception ex)
                    {
                        attemptNotes.Add($"downloaded from {url} but couldn't cache it: {ex.Message}");
                    }

                    CtyLoadResult applied = Apply(text);
                    return applied with { Message = applied.Message + $" (downloaded from {url})" };
                }
                catch (OperationCanceledException) when (ct.IsCancellationRequested)
                {
                    return CtyLoadResult.Fail("Download canceled.");
                }
                catch (Exception ex)
                {
                    attemptNotes.Add($"{url}: {ex.Message}");
                }
            }
        }
        finally
        {
            if (ownsClient) client.Dispose();
        }

        string detail = attemptNotes.Count > 0 ? " (" + string.Join("; ", attemptNotes) + ")" : "";
        return CtyLoadResult.Fail(
            "Couldn't download the country file automatically" + detail +
            $". Download cty.dat by hand from {CountryFilesUrl} and use Import.");
    }

    private static HttpClient CreateDefaultClient()
    {
        var client = new HttpClient { Timeout = TimeSpan.FromSeconds(30) };
        // Some file hosts refuse requests with no/blank User-Agent; present a normal one.
        client.DefaultRequestHeaders.UserAgent.ParseAdd(
            "Mozilla/5.0 (compatible; IcomRigControl)");
        return client;
    }

    // Parse the text and, on success, publish it to DxccResolver.
    private static CtyLoadResult Apply(string text)
    {
        CtyParseResult parsed = CtyDatabase.Parse(text);
        if (parsed.EntityCount == 0)
        {
            return new CtyLoadResult(false, 0, 0, 0,
                "That file didn't contain any DXCC entities — is it really a cty.dat?",
                parsed.Warnings);
        }

        DxccResolver.LoadedCty = parsed.Database;
        return new CtyLoadResult(
            true, parsed.EntityCount, parsed.PrefixCount, parsed.ExactCount,
            $"Loaded {parsed.EntityCount} DXCC entities " +
            $"({parsed.PrefixCount:N0} prefixes, {parsed.ExactCount:N0} exact callsigns).",
            parsed.Warnings);
    }
}

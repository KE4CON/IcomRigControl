using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;

namespace IcomRigControl.Services.Satellites;

/// <summary>Outcome of loading or downloading a TLE set.</summary>
public sealed record TleLoadResult(bool Success, int Count, string Message, IReadOnlyList<string> Warnings)
{
    public static TleLoadResult Fail(string message) => new(false, 0, message, Array.Empty<string>());
}

/// <summary>
/// Holds the two-line element sets used for satellite tracking, loaded from a cached file
/// and refreshable from Celestrak's "amateur" group. Mirrors <c>CtyService</c>'s posture:
/// IMPORT (a file already on disk) is the always-works path; DOWNLOAD is best-effort with a
/// clear manual-import fallback. Never throws out of the public methods.
///
/// TLEs go stale (orbits decay; elements are re-published often), so the UI should prompt a
/// refresh when the cache is more than a few days old — a tracker fed a month-old TLE will
/// point at the wrong patch of sky.
/// </summary>
public sealed class TleStore
{
    /// Celestrak's amateur-radio satellite group, three-line (name + 2 element lines) format.
    public const string CelestrakAmateurUrl =
        "https://celestrak.org/NORAD/elements/gp.php?GROUP=amateur&FORMAT=tle";

    private readonly string _cachePath;
    private readonly Func<HttpClient>? _httpFactory;
    private readonly List<Tle> _tles = new();

    public TleStore(string? cachePath = null, Func<HttpClient>? httpFactory = null)
    {
        _cachePath = cachePath ?? Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
            "IcomRigControl", "tle", "amateur.tle");
        _httpFactory = httpFactory;
    }

    public string CachePath => _cachePath;
    public bool HasCachedFile => File.Exists(_cachePath);
    public IReadOnlyList<Tle> All => _tles;
    public int Count => _tles.Count;

    /// <summary>When the cache file was last written (UTC), or null if there is none.</summary>
    public DateTime? CacheAgeUtc
    {
        get
        {
            try { return HasCachedFile ? File.GetLastWriteTimeUtc(_cachePath) : (DateTime?)null; }
            catch { return null; }
        }
    }

    /// <summary>Load the cached TLE file if present. Returns a quiet failure when absent.</summary>
    public TleLoadResult LoadCachedIfPresent()
    {
        if (!HasCachedFile)
            return TleLoadResult.Fail("No satellite elements loaded yet. Download or import a TLE file.");
        return LoadFromFile(_cachePath);
    }

    /// <summary>Parse a TLE file from disk and make it the active set. Never throws.</summary>
    public TleLoadResult LoadFromFile(string path)
    {
        string text;
        try { text = File.ReadAllText(path); }
        catch (Exception ex) { return TleLoadResult.Fail($"Could not read the file: {ex.Message}"); }
        return Apply(text);
    }

    /// <summary>Import a TLE file the operator supplies: cache it, then load it.</summary>
    public TleLoadResult Import(string sourcePath)
    {
        try
        {
            string? dir = Path.GetDirectoryName(_cachePath);
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
            if (!string.Equals(Path.GetFullPath(sourcePath), Path.GetFullPath(_cachePath),
                    StringComparison.OrdinalIgnoreCase))
                File.Copy(sourcePath, _cachePath, overwrite: true);
        }
        catch (Exception ex)
        {
            TleLoadResult direct = LoadFromFile(sourcePath);
            return direct with
            {
                Message = direct.Success ? direct.Message + $" (note: couldn't cache it — {ex.Message})" : direct.Message
            };
        }
        return LoadFromFile(_cachePath);
    }

    /// <summary>
    /// Best-effort download of the current amateur TLE set from Celestrak. Caches and loads
    /// on success; on failure tells the operator to download by hand and Import. Never throws.
    /// </summary>
    public async Task<TleLoadResult> DownloadLatestAsync(CancellationToken ct = default)
    {
        HttpClient client = _httpFactory?.Invoke() ?? CreateDefaultClient();
        bool ownsClient = _httpFactory is null;
        try
        {
            string text = await client.GetStringAsync(CelestrakAmateurUrl, ct).ConfigureAwait(false);
            // A real set is many lines of "1 .../2 ..."; guard against an HTML error page.
            if (text.Length < 200 || !text.Contains("\n1 ") && !text.StartsWith("1 "))
                return TleLoadResult.Fail(
                    "Celestrak's response didn't look like a TLE file. " +
                    $"Download it by hand from {CelestrakAmateurUrl} and use Import.");

            try
            {
                string? dir = Path.GetDirectoryName(_cachePath);
                if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
                await File.WriteAllTextAsync(_cachePath, text, ct).ConfigureAwait(false);
            }
            catch { /* loaded in-memory below even if caching failed */ }

            TleLoadResult applied = Apply(text);
            return applied.Success ? applied with { Message = applied.Message + " (downloaded from Celestrak)" } : applied;
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            return TleLoadResult.Fail("Download canceled.");
        }
        catch (Exception ex)
        {
            return TleLoadResult.Fail(
                $"Couldn't download elements automatically ({ex.Message}). " +
                $"Download the amateur TLE set by hand from {CelestrakAmateurUrl} and use Import.");
        }
        finally
        {
            if (ownsClient) client.Dispose();
        }
    }

    /// <summary>The TLE whose name line matches this catalog entry's tokens, or null.</summary>
    public Tle? FindFor(AmateurSatellite sat)
    {
        if (sat is null) return null;
        foreach (string token in sat.MatchTokens)
        {
            string up = token.ToUpperInvariant();
            Tle? hit = _tles.FirstOrDefault(t => t.Name.ToUpperInvariant().Contains(up));
            if (hit is not null) return hit;
        }
        return null;
    }

    /// <summary>Parse three-line (name/L1/L2) TLE text into the active set. Never throws.</summary>
    public TleLoadResult Apply(string text)
    {
        var parsed = new List<Tle>();
        var warnings = new List<string>();
        string[] lines = text.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');

        int i = 0;
        while (i < lines.Length)
        {
            string line = lines[i];
            if (line.StartsWith("1 ") && i + 1 < lines.Length && lines[i + 1].StartsWith("2 "))
            {
                // Two-line form with no name line; use the catalog number as the name.
                TryAdd(parsed, warnings, null, line, lines[i + 1]);
                i += 2;
            }
            else if (!line.StartsWith("1 ") && !line.StartsWith("2 ") && line.Trim().Length > 0
                     && i + 2 < lines.Length && lines[i + 1].StartsWith("1 ") && lines[i + 2].StartsWith("2 "))
            {
                TryAdd(parsed, warnings, line.Trim(), lines[i + 1], lines[i + 2]);
                i += 3;
            }
            else
            {
                i++;
            }
        }

        if (parsed.Count == 0)
            return new TleLoadResult(false, 0, "No valid satellite elements were found in that file.", warnings);

        _tles.Clear();
        _tles.AddRange(parsed);
        string msg = $"Loaded {parsed.Count} satellite element set(s).";
        if (warnings.Count > 0) msg += $" {warnings.Count} entr(ies) skipped.";
        return new TleLoadResult(true, parsed.Count, msg, warnings);
    }

    private static void TryAdd(List<Tle> into, List<string> warnings, string? name, string l1, string l2)
    {
        try { into.Add(Tle.Parse(l1, l2, name)); }
        catch (Exception ex) { warnings.Add($"{name ?? l1}: {ex.Message}"); }
    }

    private static HttpClient CreateDefaultClient()
    {
        var client = new HttpClient { Timeout = TimeSpan.FromSeconds(30) };
        client.DefaultRequestHeaders.UserAgent.ParseAdd("Mozilla/5.0 (compatible; IcomRigControl)");
        return client;
    }
}

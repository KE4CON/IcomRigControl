using System;
using System.Diagnostics;
using System.Net.Http;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace IcomRigControl.Services;

/// <summary>
/// Pat's <c>/api/status</c> snapshot. Field names grounded on Pat v1.1.0's
/// <c>api/types/types.go</c> (<c>Status</c>): active_listeners, connected, dialing,
/// remote_addr, http_clients, config_hash.
/// </summary>
public sealed record PatStatus(
    bool Connected,
    bool Dialing,
    string RemoteAddr,
    int ActiveListeners,
    int HttpClients,
    string ConfigHash);

/// <summary>
/// Launches and supervises the bundled <c>pat</c> helper process (in <c>pat http</c>
/// mode on localhost) and talks to it over its HTTP/JSON API — the "Pat is the engine,
/// IcomRigControl is the cockpit" design. This is a Layer-3 Service: it consumes only the
/// Pat process and (indirectly, through Pat's own hamlib config) IcomRigControl's Rig
/// Server. It touches NO radio layer directly, so Winlink transmit still goes through CAT
/// → the Rig Server → the TX-Inhibit + SWR guard.
///
/// The config-writing half lives in the pure <see cref="PatConfigWriter"/> (fully unit-
/// tested). This class adds process supervision + a thin, resilient HTTP client. Status
/// parsing is factored out (<see cref="ParseStatus"/>) so it is testable without a network,
/// and the HTTP calls never throw to the caller — a down/absent Pat returns null.
/// </summary>
public sealed class WinlinkService : IDisposable
{
    private readonly HttpClient _http;
    private readonly string _baseUrl;      // e.g. "http://localhost:8080"
    private Process? _pat;
    private readonly object _procLock = new();
    private bool _soundCardInUse;

    /// <param name="httpClient">
    /// HTTP client for Pat's API. A short timeout is appropriate (localhost); the caller
    /// sets it. Injected so the API client is testable against a stub listener.
    /// </param>
    /// <param name="httpAddr">Pat's web listen address, "host:port" (the config http_addr; default "localhost:8080").</param>
    public WinlinkService(HttpClient httpClient, string httpAddr = "localhost:8080")
    {
        _http = httpClient ?? throw new ArgumentNullException(nameof(httpClient));
        _baseUrl = "http://" + (string.IsNullOrWhiteSpace(httpAddr) ? "localhost:8080" : httpAddr);
    }

    /// <summary>
    /// The transport the operator has selected (drives the sound-card arbitration below).
    /// Setting it re-evaluates whether the radio's sound card must be released, from the last
    /// observed Pat status. Manual selection only — never changed silently by the service.
    /// </summary>
    public WinlinkTransport SelectedTransport
    {
        get => _selectedTransport;
        set
        {
            if (_selectedTransport == value) return;
            _selectedTransport = value;
            ReevaluateSoundCard(_lastConnected);
        }
    }
    private WinlinkTransport _selectedTransport = WinlinkTransport.Pactor;
    private bool _lastConnected;

    /// <summary>
    /// Raised when IcomRigControl must release (true) or may resume (false) the radio's USB
    /// sound card, because a VARA session went live / ended. The UI subscribes and stops/starts
    /// its own audio features (RX decode, Band DVR, remote audio, SSTV, …). Only VARA transports
    /// ever raise true (see <see cref="WinlinkTransports.ShouldReleaseSoundCard"/>); Pactor and
    /// Telnet never do.
    /// </summary>
    public event Action<bool>? SoundCardInUseChanged;

    /// <summary>True while a VARA session is holding the sound card under the current selection.</summary>
    public bool SoundCardInUse => _soundCardInUse;

    /// <summary>
    /// Feed the latest Pat status (e.g. from a poll loop) so the service can arbitrate the sound
    /// card. Raises <see cref="SoundCardInUseChanged"/> only on a real transition. Passing null
    /// (Pat unreachable) is treated as not-connected, which releases the card back to us.
    /// </summary>
    public void NotifyStatus(PatStatus? status) => ReevaluateSoundCard(status?.Connected == true);

    private void ReevaluateSoundCard(bool connected)
    {
        _lastConnected = connected;
        bool release = WinlinkTransports.ShouldReleaseSoundCard(_selectedTransport, connected);
        if (release == _soundCardInUse) return;
        _soundCardInUse = release;
        SoundCardInUseChanged?.Invoke(release);
    }

    /// <summary>True if we currently own a live Pat process we launched.</summary>
    public bool IsPatRunning
    {
        get { lock (_procLock) { return _pat is { HasExited: false }; } }
    }

    /// <summary>
    /// Launches <c>pat --config &lt;configPath&gt; http</c> (Pat reads its listen address
    /// from the config's http_addr). Returns true if the process started. If a Pat we own
    /// is already running, returns true without launching a second one. Never throws.
    /// </summary>
    public bool StartPat(string patExePath, string configPath)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(patExePath) || !System.IO.File.Exists(patExePath)) return false;
            lock (_procLock)
            {
                if (_pat is { HasExited: false }) return true;

                var psi = new ProcessStartInfo
                {
                    FileName = patExePath,
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    WorkingDirectory = System.IO.Path.GetDirectoryName(patExePath) ?? "",
                };
                if (!string.IsNullOrWhiteSpace(configPath))
                {
                    psi.ArgumentList.Add("--config");
                    psi.ArgumentList.Add(configPath);
                }
                psi.ArgumentList.Add("http");

                _pat = Process.Start(psi);
                return _pat is not null;
            }
        }
        catch { return false; }
    }

    /// <summary>Stops the Pat process we launched, if any. Safe to call when none is running. Never throws.</summary>
    public void StopPat()
    {
        lock (_procLock)
        {
            try
            {
                if (_pat is { HasExited: false })
                {
                    _pat.Kill(entireProcessTree: true);
                    _pat.WaitForExit(3000);
                }
            }
            catch { /* best-effort */ }
            finally
            {
                try { _pat?.Dispose(); } catch { }
                _pat = null;
            }
        }
    }

    /// <summary>
    /// GETs Pat's <c>/api/status</c> and returns the parsed snapshot, or null if Pat is
    /// unreachable or the body is unparseable. Never throws.
    /// </summary>
    public async Task<PatStatus?> GetStatusAsync(CancellationToken ct = default)
    {
        try
        {
            string json = await _http.GetStringAsync(_baseUrl + "/api/status", ct).ConfigureAwait(false);
            return ParseStatus(json);
        }
        catch
        {
            return null; // Pat down / not yet listening / bad body
        }
    }

    /// <summary>True if Pat's web API answers at all (used to wait for <c>pat http</c> to come up).</summary>
    public async Task<bool> IsApiReachableAsync(CancellationToken ct = default)
        => await GetStatusAsync(ct).ConfigureAwait(false) is not null;

    /// <summary>
    /// Parses Pat's <c>/api/status</c> JSON into a <see cref="PatStatus"/>. Pure and
    /// defensive — a missing field takes its zero value, and malformed JSON returns null.
    /// Grounded on Pat v1.1.0 <c>api/types/types.go</c>.
    /// </summary>
    public static PatStatus? ParseStatus(string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) return null;
        try
        {
            using var doc = JsonDocument.Parse(json);
            var r = doc.RootElement;
            if (r.ValueKind != JsonValueKind.Object) return null;

            bool connected = GetBool(r, "connected");
            bool dialing = GetBool(r, "dialing");
            string remote = GetString(r, "remote_addr");
            int listeners = CountArray(r, "active_listeners");
            int clients = CountArray(r, "http_clients");
            string hash = GetString(r, "config_hash");
            return new PatStatus(connected, dialing, remote, listeners, clients, hash);
        }
        catch
        {
            return null;
        }
    }

    private static bool GetBool(JsonElement o, string name)
        => o.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.True;

    private static string GetString(JsonElement o, string name)
        => o.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String ? (v.GetString() ?? "") : "";

    private static int CountArray(JsonElement o, string name)
        => o.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.Array ? v.GetArrayLength() : 0;

    public void Dispose() => StopPat();
}

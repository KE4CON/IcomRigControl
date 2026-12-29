using System.Globalization;
using System.Net;
using System.Net.Sockets;
using System.Reflection;
using System.Text.RegularExpressions;
using IcomRigControl.CivEngine;
using IcomRigControl.RigModel;

namespace IcomRigControl.Services;

/// <summary>What a connected program asked for, and what it was told.</summary>
public sealed record HrdRequestSeen(string Request, string Reply, bool Understood);

/// <summary>
/// Stands in for HRD Rig Control, so that a program which gets its radio from Ham Radio Deluxe
/// (DM780, or WSJT-X / JS8Call set to "Ham Radio Deluxe") can use the radio IcomRigControl holds.
/// It answers the requests in HRD Software's published list (see <see cref="HrdProtocol"/>) plus
/// the few more that the open-source JS8Call client sends (get radios, get vfo-count, get / set
/// frequencies). HRD Rig Control must not run at the same time: both answer on the same port.
///
/// UNPROVEN with DM780: which requests DM780 sends is not published. Every different request is
/// reported once through <see cref="RequestSeen"/>, so a first try shows what is missing.
///
/// Transmit goes through <see cref="Transceiver.SetPttAsync"/>, so Receive-Only (TX Inhibit) and the
/// SWR guard hold. If the program that keyed the radio disconnects, the radio is unkeyed.
/// The protocol has no password, so this listens on this computer only (127.0.0.1).
/// </summary>
public sealed partial class HrdRadioServer : IAsyncDisposable
{
    internal const string Ok = "OK";
    // HRD's own wording for a refusal is not published; clients only look for "OK".
    internal const string Refused = "Error";

    private const string Context = "1"; // one radio, so one context
    private const string DataOff = "Off";
    private const string DataOn = "D1";
    private const int LevelMax = 255;
    private const int MaxRemembered = 500;
    private static readonly TimeSpan DataModeCacheTime = TimeSpan.FromSeconds(5);

    private static readonly string[] Filters = { "FIL1", "FIL2", "FIL3" };
    private static readonly (string Name, byte Sub)[] FunctionButtons =
    {
        ("NB", CivCommands.FuncNoiseBlanker),
        ("NR", CivCommands.FuncNoiseReduct),
        ("ANF", CivCommands.FuncAutoNotch),
    };
    private static readonly (string Name, byte Sub)[] Sliders =
    {
        ("AF gain", CivCommands.AfGain),
        ("RF gain", CivCommands.RfGain),
        ("RF power", CivCommands.RfPower),
        ("Mic gain", CivCommands.MicGain),
    };

    private readonly Transceiver _rig;
    private readonly string _radioName;
    private readonly string[] _modes;
    private readonly HashSet<string> _seen = new();
    private TcpListener? _listener;
    private CancellationTokenSource? _cts;
    private int _clientCount;
    private bool _dataOn;
    private DateTime _dataReadAt = DateTime.MinValue;

    public int Port { get; }
    public bool IsRunning { get; private set; }
    public int ClientCount => Volatile.Read(ref _clientCount);

    /// Raised when a program connects or disconnects.
    public event EventHandler? ClientsChanged;
    /// Raised the first time each different request arrives (numbers in it do not count as different).
    public event EventHandler<HrdRequestSeen>? RequestSeen;

    public HrdRadioServer(Transceiver rig, int port = HrdProtocol.DefaultPort)
    {
        _rig = rig;
        Port = port;
        _radioName = BandPlan.DisplayName(rig.Model);
        var modes = new List<string> { "LSB", "USB", "AM", "CW", "RTTY", "FM", "CW-R", "RTTY-R" };
        if (rig.Model == RadioModel.IC705) modes.Add("DV");
        _modes = modes.ToArray();
    }

    public void Start()
    {
        Stop();
        var listener = new TcpListener(IPAddress.Loopback, Port);
        listener.Start();
        _listener = listener;
        _cts = new CancellationTokenSource();
        IsRunning = true;
        _ = AcceptLoopAsync(listener, _cts.Token);
    }

    public void Stop()
    {
        _cts?.Cancel();
        try { _listener?.Stop(); } catch (SocketException) { /* already down */ }
        _listener = null;
        _cts?.Dispose();
        _cts = null;
        IsRunning = false;
    }

    private async Task AcceptLoopAsync(TcpListener listener, CancellationToken ct)
    {
        while (!ct.IsCancellationRequested)
        {
            TcpClient client;
            try { client = await listener.AcceptTcpClientAsync(ct); }
            catch (OperationCanceledException) { break; }
            catch (ObjectDisposedException) { break; }
            catch (InvalidOperationException) { break; } // listener stopped
            catch (SocketException) { if (ct.IsCancellationRequested) break; continue; }
            _ = HandleClientAsync(client, ct);
        }
    }

    private async Task HandleClientAsync(TcpClient client, CancellationToken ct)
    {
        Interlocked.Increment(ref _clientCount);
        ClientsChanged?.Invoke(this, EventArgs.Empty);
        var session = new Session();
        try
        {
            using (client)
            {
                client.NoDelay = true;
                await using var stream = client.GetStream();
                var pending = new List<byte>();
                var chunk = new byte[4096];
                int read;
                while ((read = await stream.ReadAsync(chunk, ct)) > 0)
                {
                    pending.AddRange(chunk.AsSpan(0, read).ToArray());
                    while (HrdProtocol.TakeRequest(pending) is { } request)
                    {
                        if (request.Text.Length == 0) continue;
                        string reply = await AnswerAsync(request.Text, session, ct);
                        await stream.WriteAsync(HrdProtocol.Encode(reply, request.Framing), ct);
                    }
                }
            }
        }
        catch (OperationCanceledException) { /* the server was stopped */ }
        catch (IOException) { /* the program went away */ }
        catch (InvalidDataException ex) { Report("(unreadable message)", ex.Message, false); }
        finally
        {
            // Never leave the radio transmitting for a program that is no longer there.
            if (session.Keyed)
            {
                try { await _rig.SetPttAsync(false, CancellationToken.None); }
                catch (Exception ex) { Report("(unkey after disconnect)", ex.Message, false); }
            }
            Interlocked.Decrement(ref _clientCount);
            ClientsChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    /// What one connected program has done that must be undone when it leaves.
    internal sealed class Session { public bool Keyed; }

    /// <summary>Answers one request. Never throws except for cancellation.</summary>
    internal async Task<string> AnswerAsync(string request, Session session, CancellationToken ct)
    {
        string command = ContextPrefix().Replace(request, "").Trim();
        string? reply;
        try { reply = await DispatchAsync(command, session, ct); }
        catch (OperationCanceledException) when (ct.IsCancellationRequested) { throw; }
        catch (Exception ex)
        {
            Report(command, $"{Refused}: {ex.Message}", false);
            return Refused;
        }
        Report(command, reply ?? "(not understood)", reply is not null);
        return reply ?? Refused;
    }

    private void Report(string request, string reply, bool understood)
    {
        lock (_seen)
        {
            if (_seen.Count >= MaxRemembered || !_seen.Add(Digits().Replace(request.ToLowerInvariant(), "#")))
                return;
        }
        RequestSeen?.Invoke(this, new HrdRequestSeen(request, reply, understood));
    }

    /// Null when the request is not one we know.
    private async Task<string?> DispatchAsync(string command, Session session, CancellationToken ct)
    {
        var words = command.Split((char[]?)null, 3, StringSplitOptions.RemoveEmptyEntries);
        if (words.Length < 2) return null;
        string what = $"{words[0]} {words[1]}".ToLowerInvariant();
        string rest = words.Length > 2 ? words[2].Trim() : "";

        switch (what)
        {
            case "get id": return "IcomRigControl";
            case "get version":
                return Assembly.GetExecutingAssembly().GetName().Version?.ToString() ?? "1.0.0.0";
            case "get context": return Context;
            case "get logbookupdates": return "0"; // our log is not HRD's
            case "get user-active": return "0";
            case "get radios": return _rig.IsConnected ? $"{Context}:{_radioName}" : "";
            case "get radio": return _rig.IsConnected ? _radioName : "";
            case "get vfo-count": return "2";
            case "get frequency": return Number(_rig.FrequencyHz);
            case "get frequencies": return $"{Number(_rig.FrequencyHz)}-{Number(OtherVfoHz)}";
            case "get buttons":
                return string.Join(",", new[] { "TX", "Split" }.Concat(FunctionButtons.Select(b => b.Name)));
            case "get button-select": return ReadButton(Name(rest));
            case "get dropdowns": return "Mode,Data,Filter";
            case "get dropdown-list": return Choices(Name(rest)) is { } list ? string.Join(",", list) : null;
            case "get dropdown-text": return await ReadDropdownAsync(Name(rest), ct);
            case "get sliders": return string.Join(",", Sliders.Select(s => s.Name));
            case "get slider-range": return FindSlider(rest, out _) is null ? null : $"0,{LevelMax}";
            case "get slider-pos":
                return FindSlider(rest, out _) is { } sub
                    ? Number(_rig.Levels.TryGetValue(sub, out int raw) ? raw : 0)
                    : null;
            case "get smeter-main": return SMeter();

            case "set frequency-hz":
                return TryFrequency(rest, out long hz) ? await SetFrequencyAsync(hz, ct) : Refused;
            case "set frequencies-hz":
            {
                var pair = rest.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
                if (pair.Length != 2 || !TryFrequency(pair[0], out long a) || !TryFrequency(pair[1], out long b))
                    return Refused;
                if (a != _rig.FrequencyHz) await _rig.SetFrequencyAsync(a, ct);
                if (b != _rig.UnselectedVfoFrequencyHz) await _rig.SetUnselectedVfoFrequencyAsync(b, ct);
                return Ok;
            }
            case "set button-select": return await PressAsync(rest, session, ct);
            case "set dropdown": return await ChooseAsync(rest, ct);
            case "set slider-pos":
            {
                if (FindSlider(rest, out string value) is not { } level) return null;
                if (!int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out int pos) || pos > LevelMax)
                    return Refused;
                await _rig.SetLevelAsync(level, pos, ct);
                return Ok;
            }
            default: return null;
        }
    }

    /// The other VFO is unknown until the first read; give the one in use rather than zero.
    private long OtherVfoHz =>
        _rig.UnselectedVfoFrequencyHz > 0 ? _rig.UnselectedVfoFrequencyHz : _rig.FrequencyHz;

    private async Task<string> SetFrequencyAsync(long hz, CancellationToken ct)
    {
        await _rig.SetFrequencyAsync(hz, ct);
        return Ok;
    }

    private bool TryFrequency(string text, out long hz)
    {
        var (low, high) = BandPlan.CoverageHz(_rig.Model);
        return long.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out hz) && hz >= low && hz <= high;
    }

    private string? ReadButton(string name)
    {
        if (Same(name, "TX")) return Bit(_rig.PttActive);
        if (Same(name, "Split")) return Bit(_rig.SplitOn);
        return FindFunction(name) is { } sub ? Bit(_rig.Functions.TryGetValue(sub, out int v) && v != 0) : null;
    }

    private async Task<string?> PressAsync(string rest, Session session, CancellationToken ct)
    {
        int space = rest.LastIndexOf(' ');
        if (space < 0) return null;
        string name = Name(rest[..space]);
        string value = rest[(space + 1)..];
        if (value is not ("0" or "1")) return Refused;
        bool on = value == "1";

        if (Same(name, "TX"))
        {
            if (on && _rig.TransmitInhibited) return Refused;
            if (on) session.Keyed = true; // before keying, so a drop in between still unkeys
            await _rig.SetPttAsync(on, ct);
            if (!on) session.Keyed = false;
            return Ok;
        }
        if (Same(name, "Split"))
        {
            await _rig.SetSplitAsync(on, ct);
            return Ok;
        }
        if (FindFunction(name) is not { } sub) return null;
        await _rig.SetFunctionAsync(sub, on, ct);
        return Ok;
    }

    private string[]? Choices(string dropdown) =>
        Same(dropdown, "Mode") ? _modes
        : Same(dropdown, "Data") ? new[] { DataOff, DataOn }
        : Same(dropdown, "Filter") ? Filters
        : null;

    private async Task<string?> ReadDropdownAsync(string dropdown, CancellationToken ct)
    {
        if (Same(dropdown, "Mode")) return $"Mode: {PlainMode}";
        if (Same(dropdown, "Data")) return $"Data: {(await DataModeOnAsync(ct) ? DataOn : DataOff)}";
        if (Same(dropdown, "Filter"))
            return $"Filter: {(_rig.FilterNumber is >= 1 and <= 3 ? Filters[_rig.FilterNumber - 1] : "")}";
        return null;
    }

    /// "set dropdown {name} {item} {key}": the item's name decides, and its number only if the name is unknown.
    private async Task<string?> ChooseAsync(string rest, CancellationToken ct)
    {
        var parts = rest.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length < 2) return null;
        string dropdown = Name(parts[0]);
        if (Choices(dropdown) is not { } list) return null;
        int index = Array.FindIndex(list, item => Same(item, Name(parts[1])));
        if (index < 0 && (parts.Length < 3 || !int.TryParse(parts[2], out index))) return Refused;
        if (index < 0 || index >= list.Length) return Refused;

        if (Same(dropdown, "Mode"))
        {
            // A program that sets the mode it is already in must not disturb the filter or data mode.
            if (Same(PlainMode, list[index])) return Ok;
            await _rig.SetModeAsync(list[index], ct);
            _dataReadAt = DateTime.MinValue; // ask the radio again
            return Ok;
        }
        if (Same(dropdown, "Data")) return await SetDataModeAsync(list[index] == DataOn, ct);

        var state = await _rig.QueryModeStateAsync(ct: ct);
        byte filter = (byte)(index + 1);
        if (state is { FromCommand26: true } s) await _rig.RestoreModeStateAsync(s with { Filter = filter }, ct);
        else await _rig.SetFilterAsync(filter, ct);
        return Ok;
    }

    private string PlainMode => _rig.Mode.EndsWith("-D", StringComparison.Ordinal) ? _rig.Mode[..^2] : _rig.Mode;

    private async Task<bool> DataModeOnAsync(CancellationToken ct)
    {
        if (DateTime.UtcNow - _dataReadAt < DataModeCacheTime || _rig.PttActive) return _dataOn;
        _dataReadAt = DateTime.UtcNow;
        if (await _rig.QueryModeStateAsync(ct: ct) is { FromCommand26: true } state) _dataOn = state.DataMode;
        return _dataOn;
    }

    private async Task<string> SetDataModeAsync(bool on, CancellationToken ct)
    {
        // Only voice modes have a data setting on these radios (USB-D, LSB-D, AM-D, FM-D).
        if (PlainMode is not ("USB" or "LSB" or "AM" or "FM")) return on ? Refused : Ok;
        if (await _rig.QueryModeStateAsync(ct: ct) is not { FromCommand26: true } state) return Refused;
        if (state.DataMode != on) await _rig.RestoreModeStateAsync(state with { DataMode = on }, ct);
        _dataOn = on;
        _dataReadAt = DateTime.UtcNow;
        return Ok;
    }

    /// "S4,65,255": reading, raw value, largest raw value (the example in HRD's post).
    private string SMeter()
    {
        const double s9Dbm = -73, s0Dbm = -127, s9Raw = 120, dbPerS9Plus = 60, rawPerS9Plus = 121;
        double dbm = _rig.SMeterDbm;
        double raw = dbm <= s9Dbm
            ? (dbm - s0Dbm) / (s9Dbm - s0Dbm) * s9Raw
            : s9Raw + (dbm - s9Dbm) / dbPerS9Plus * rawPerS9Plus;
        string text = dbm > s9Dbm + 0.5 ? $"S9+{Number((long)Math.Round(dbm - s9Dbm))}" : $"S{_rig.SMeterS}";
        return $"{text},{Number((long)Math.Clamp(Math.Round(raw), 0, LevelMax))},{LevelMax}";
    }

    private static byte? FindFunction(string name)
    {
        foreach (var b in FunctionButtons) if (Same(name, b.Name)) return b.Sub;
        return null;
    }

    /// Slider requests are "{radio} {slider}" and, when setting, a value after them. Radio names can
    /// hold spaces, so the slider is found by its own name, wherever it stands.
    private static byte? FindSlider(string rest, out string value)
    {
        string text = Name(rest);
        value = "";
        foreach (var s in Sliders)
        {
            int at = text.IndexOf(s.Name, StringComparison.OrdinalIgnoreCase);
            if (at < 0) continue;
            value = text[(at + s.Name.Length)..].Trim();
            return s.Sub;
        }
        return null;
    }

    /// Names arrive as {Main Mode} or as Main~Mode.
    private static string Name(string text) => text.Replace("{", "").Replace("}", "").Replace('~', ' ').Trim();
    private static bool Same(string a, string b) => string.Equals(a, b, StringComparison.OrdinalIgnoreCase);
    private static string Bit(bool on) => on ? "1" : "0";
    private static string Number(long n) => n.ToString(CultureInfo.InvariantCulture);

    [GeneratedRegex(@"^\s*\[\s*\d*\s*\]")] private static partial Regex ContextPrefix();
    [GeneratedRegex(@"\d+")] private static partial Regex Digits();

    public ValueTask DisposeAsync()
    {
        Stop();
        return ValueTask.CompletedTask;
    }
}

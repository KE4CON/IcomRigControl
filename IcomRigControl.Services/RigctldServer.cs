using System.Globalization;
using System.Net;
using System.Net.Sockets;
using System.Text;
using IcomRigControl.RigModel;

namespace IcomRigControl.Services;

/// <summary>
/// A Hamlib NET rigctl-compatible TCP server. It lets other ham software
/// (WSJT-X, N1MM+, JTDX, fldigi, Log4OM, …) use IcomRigControl as their "radio" —
/// pointing their rig control at this host:port exactly the way they'd point at a
/// real <c>rigctld</c> or at HRD. This makes IcomRigControl the single owner/arbiter
/// of the CI-V port, so the app keeps its scope/decoders/logging while other programs
/// drive frequency/mode/PTT over TCP, with no com0com splitter needed for them.
///
/// Consumes only the <see cref="Transceiver"/> (Layer 2), like every other service, so
/// PTT still honors <see cref="Transceiver.TransmitInhibited"/> and the SWR guard. It
/// speaks the text protocol described in <see cref="RigctldProtocol"/>. Distinct from
/// the Phase 9 <c>CivTcpServer</c>, which is a proprietary raw-CI-V relay that only
/// another IcomRigControl client can use — WSJT-X/N1MM cannot.
///
/// SECURITY: the rigctl protocol has no authentication, so the server binds to
/// localhost (127.0.0.1) by default. Set <paramref name="allowLan"/> only on a trusted
/// network — anyone who can reach the port can retune and key the radio.
/// </summary>
public sealed class RigctldServer : IAsyncDisposable
{
    private readonly Transceiver _rig;
    private readonly RadioModel _model;
    private readonly int _port;
    private readonly bool _allowLan;

    private TcpListener? _listener;
    private CancellationTokenSource? _cts;
    private int _clientCount;

    // Split state tracked server-side. In this version we accept split commands and
    // report them back consistently, but do not drive the radio into hardware split
    // (WSJT-X's "Fake It"/"None" split needs only set_freq, which we do honor). Real
    // hardware split is a later refinement.
    private bool _split;
    private long _splitTxHz;
    private string _splitTxMode = "USB";

    public bool IsRunning { get; private set; }
    public int Port => _port;
    public bool AllowLan => _allowLan;
    public int ClientCount => Volatile.Read(ref _clientCount);

    /// Raised when a client connects or disconnects (for a UI status line).
    public event EventHandler? ClientsChanged;

    public RigctldServer(Transceiver rig, RadioModel model,
        int port = RigctldProtocol.DefaultPort, bool allowLan = false)
    {
        _rig = rig;
        _model = model;
        _port = port;
        _allowLan = allowLan;
    }

    public void Start()
    {
        Stop();
        var addr = _allowLan ? IPAddress.Any : IPAddress.Loopback;
        _listener = new TcpListener(addr, _port);
        _listener.Start();
        _cts = new CancellationTokenSource();
        IsRunning = true;
        _ = AcceptLoopAsync(_listener, _cts.Token);
    }

    public void Stop()
    {
        _cts?.Cancel();
        try { _listener?.Stop(); } catch { /* already down */ }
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
            catch { continue; } // transient accept error; keep serving
            _ = HandleClientAsync(client, ct);
        }
    }

    private async Task HandleClientAsync(TcpClient client, CancellationToken ct)
    {
        Interlocked.Increment(ref _clientCount);
        ClientsChanged?.Invoke(this, EventArgs.Empty);
        try
        {
            using (client)
            {
                client.NoDelay = true;
                await using var stream = client.GetStream();
                using var reader = new StreamReader(stream, Encoding.ASCII);
                var writer = new StreamWriter(stream, new UTF8Encoding(false))
                {
                    AutoFlush = true,
                    NewLine = "\n",
                };
                string? line;
                while (!ct.IsCancellationRequested && (line = await reader.ReadLineAsync(ct)) != null)
                {
                    line = line.Trim();
                    if (line.Length == 0) continue;
                    bool keepOpen = await DispatchAsync(line, writer, ct);
                    if (!keepOpen) break;
                }
            }
        }
        catch { /* client disconnected / I/O error — never crash the server */ }
        finally
        {
            Interlocked.Decrement(ref _clientCount);
            ClientsChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    /// <summary>
    /// Parses and handles one protocol line. Returns false to close the connection
    /// (the quit command). Visible for testing.
    /// </summary>
    internal async Task<bool> DispatchAsync(string line, TextWriter writer, CancellationToken ct)
    {
        var tokens = line.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        if (tokens.Length == 0) return true;

        // Resolve the command to a canonical name. Accept short letters (F/f/M/m/…),
        // backslash long names (\dump_state), bare long names (dump_state), and an
        // optional leading extended-response punctuation char before a short letter.
        string tok = tokens[0];
        string name;
        if (tok.StartsWith('\\'))
        {
            name = tok[1..];
        }
        else
        {
            if (tok.Length > 1 && !char.IsLetterOrDigit(tok[0]))
                tok = tok[1..]; // drop an ERP punctuation prefix (output format unchanged in v1)
            name = tok.Length == 1 && char.IsLetter(tok[0]) ? ShortToLong(tok[0]) : tok;
        }

        string Arg(int i) => i < tokens.Length - 1 ? tokens[i + 1] : "";
        async Task Rprt(int code) => await writer.WriteLineAsync($"RPRT {code}");

        switch (name)
        {
            case "set_freq":
                if (long.TryParse(Arg(0), NumberStyles.Any, CultureInfo.InvariantCulture, out long hz) ||
                    (double.TryParse(Arg(0), NumberStyles.Any, CultureInfo.InvariantCulture, out double dhz) && (hz = (long)dhz) >= 0))
                {
                    await _rig.SetFrequencyAsync(hz, ct);
                    await Rprt(RigctldProtocol.RprtOk);
                }
                else await Rprt(RigctldProtocol.RprtEinval);
                return true;

            case "get_freq":
                await writer.WriteLineAsync(_rig.FrequencyHz.ToString(CultureInfo.InvariantCulture));
                return true;

            case "set_mode":
            {
                string token = Arg(0);
                if (token == "?")
                {
                    await writer.WriteLineAsync("USB LSB CW CWR RTTY RTTYR AM FM PKTUSB PKTLSB PKTFM");
                    return true;
                }
                string? local = RigctldProtocol.HamlibToLocalMode(token);
                if (local is null) { await Rprt(RigctldProtocol.RprtEinval); return true; }
                await _rig.SetModeAsync(local, ct);
                await Rprt(RigctldProtocol.RprtOk);
                return true;
            }

            case "get_mode":
            {
                string local = string.IsNullOrEmpty(_rig.Mode) ? "USB" : _rig.Mode;
                await writer.WriteLineAsync(RigctldProtocol.LocalToHamlibMode(local));
                await writer.WriteLineAsync(RigctldProtocol.DefaultPassbandHz(local)
                    .ToString(CultureInfo.InvariantCulture));
                return true;
            }

            case "set_ptt":
            {
                if (!int.TryParse(Arg(0), out int p)) { await Rprt(RigctldProtocol.RprtEinval); return true; }
                bool tx = p != RigctldProtocol.PttOff;
                if (tx && _rig.TransmitInhibited) { await Rprt(RigctldProtocol.RprtEnavail); return true; }
                await _rig.SetPttAsync(tx, ct);
                await Rprt(RigctldProtocol.RprtOk);
                return true;
            }

            case "get_ptt":
                await writer.WriteLineAsync(_rig.PttActive
                    ? RigctldProtocol.PttOn.ToString(CultureInfo.InvariantCulture)
                    : RigctldProtocol.PttOff.ToString(CultureInfo.InvariantCulture));
                return true;

            case "set_vfo":
                await Rprt(RigctldProtocol.RprtOk); // single-VFO model: accept, no-op
                return true;

            case "get_vfo":
                await writer.WriteLineAsync("VFOA");
                return true;

            case "set_split_vfo":
                _split = Arg(0) != "0"; // TX VFO token (Arg(1)) accepted but not acted on
                await Rprt(RigctldProtocol.RprtOk);
                return true;

            case "get_split_vfo":
                await writer.WriteLineAsync(_split ? "1" : "0");
                await writer.WriteLineAsync("VFOB");
                return true;

            case "set_split_freq":
                if (long.TryParse(Arg(0), NumberStyles.Any, CultureInfo.InvariantCulture, out long sf))
                { _splitTxHz = sf; await Rprt(RigctldProtocol.RprtOk); }
                else await Rprt(RigctldProtocol.RprtEinval);
                return true;

            case "get_split_freq":
                await writer.WriteLineAsync(_splitTxHz.ToString(CultureInfo.InvariantCulture));
                return true;

            case "set_split_mode":
            {
                string? local = RigctldProtocol.HamlibToLocalMode(Arg(0));
                if (local is not null) _splitTxMode = local;
                await Rprt(RigctldProtocol.RprtOk);
                return true;
            }

            case "get_split_mode":
                await writer.WriteLineAsync(RigctldProtocol.LocalToHamlibMode(_splitTxMode));
                await writer.WriteLineAsync(RigctldProtocol.DefaultPassbandHz(_splitTxMode)
                    .ToString(CultureInfo.InvariantCulture));
                return true;

            case "dump_state":
                await writer.WriteAsync(RigctldProtocol.BuildDumpState(_model));
                return true;

            case "chk_vfo":
                await writer.WriteLineAsync("0"); // we are not in vfo (-o) mode
                return true;

            case "get_powerstat":
                await writer.WriteLineAsync("1"); // assume on (we can't read standby state)
                return true;

            case "set_powerstat":
                if (Arg(0) == "0") await _rig.PowerOffAsync(ct);
                else await _rig.PowerOnAsync(ct);
                await Rprt(RigctldProtocol.RprtOk);
                return true;

            case "get_info":
                await writer.WriteLineAsync("IcomRigControl");
                return true;

            case "quit":
            case "q":
                return false;

            default:
                await Rprt(RigctldProtocol.RprtEinval);
                return true;
        }
    }

    private static string ShortToLong(char c) => c switch
    {
        'F' => "set_freq",   'f' => "get_freq",
        'M' => "set_mode",   'm' => "get_mode",
        'T' => "set_ptt",    't' => "get_ptt",
        'V' => "set_vfo",    'v' => "get_vfo",
        'S' => "set_split_vfo", 's' => "get_split_vfo",
        'I' => "set_split_freq", 'i' => "get_split_freq",
        'X' => "set_split_mode", 'x' => "get_split_mode",
        'q' => "quit",
        _ => c.ToString(),
    };

    /// <summary>
    /// The IPv4 addresses of this computer on its networks (for showing which
    /// host another program should point at when LAN access is enabled). Loopback
    /// is excluded — that's always 127.0.0.1.
    /// </summary>
    public static List<string> GetLanHosts()
    {
        var hosts = new List<string>();
        try
        {
            foreach (var ni in System.Net.NetworkInformation.NetworkInterface.GetAllNetworkInterfaces())
            {
                if (ni.OperationalStatus != System.Net.NetworkInformation.OperationalStatus.Up) continue;
                if (ni.NetworkInterfaceType == System.Net.NetworkInformation.NetworkInterfaceType.Loopback) continue;
                foreach (var ip in ni.GetIPProperties().UnicastAddresses)
                {
                    if (ip.Address.AddressFamily == AddressFamily.InterNetwork)
                        hosts.Add(ip.Address.ToString());
                }
            }
        }
        catch { /* enumeration not available — return what we have */ }
        return hosts;
    }

    public async ValueTask DisposeAsync()
    {
        Stop();
        await Task.CompletedTask;
    }
}

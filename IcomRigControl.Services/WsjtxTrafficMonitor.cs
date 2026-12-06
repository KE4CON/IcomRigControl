using System;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;

namespace IcomRigControl.Services;

/// <summary>
/// Listens to WSJT-X's native UDP feed (default 127.0.0.1:2237) and turns its
/// live Decode stream into enriched <see cref="TrafficDecode"/> rows for an FT8
/// traffic monitor — the "Band Activity" WSJT-X is hearing, shown inside
/// IcomRigControl. It is strictly RECEIVE-ONLY: it opens a UDP socket and reads;
/// it never transmits, touches the radio, or replies to WSJT-X.
///
/// It consumes nothing from the radio layers (pure UDP + <see cref="DxccResolver"/>),
/// so it sits cleanly in the Services layer. Parsing is delegated to
/// <see cref="WsjtxProtocol"/> (grounded on NetworkMessage.hpp). Status messages
/// keep the current dial frequency/mode so each decode's audio offset can be
/// turned into a real RF frequency.
/// </summary>
public sealed class WsjtxTrafficMonitor : IDisposable
{
    private readonly int _port;
    private readonly string? _address;
    private UdpClient? _client;
    private CancellationTokenSource? _cts;
    private Task? _loop;

    public WsjtxTrafficMonitor(int port = 2237, string? address = null)
    {
        _port = port;
        _address = address;
    }

    public bool IsRunning { get; private set; }

    /// The dial frequency (Hz) and mode last reported by WSJT-X Status, so the
    /// UI can show context even between decodes. 0 / "" until the first Status.
    public ulong DialFrequencyHz { get; private set; }
    public string Mode { get; private set; } = "";

    /// Raised for every decoded signal. May fire on a background thread — the UI
    /// marshals to its dispatcher.
    public event EventHandler<TrafficDecode>? DecodeReceived;

    /// Raised whenever WSJT-X reports its operating context (dial/mode changed, etc.).
    public event EventHandler<WsjtxStatus>? StatusReceived;

    /// Raised when WSJT-X announces it is closing.
    public event EventHandler? WsjtxClosed;

    /// Non-fatal problems (bind failures, receive errors) surface here instead of throwing.
    public event EventHandler<string>? ErrorRecorded;

    public void Start()
    {
        if (IsRunning) return;
        try
        {
            _client = CreateClient();
        }
        catch (Exception ex)
        {
            ErrorRecorded?.Invoke(this, $"Could not open UDP port {_port}: {ex.Message}");
            _client = null;
            return;
        }

        _cts = new CancellationTokenSource();
        IsRunning = true;
        _loop = Task.Run(() => ReceiveLoopAsync(_cts.Token));
    }

    public void Stop()
    {
        if (!IsRunning) return;
        IsRunning = false;
        try { _cts?.Cancel(); } catch { /* ignore */ }
        try { _client?.Close(); } catch { /* ignore */ }
        _client = null;
    }

    private UdpClient CreateClient()
    {
        // Multicast address configured -> bind to Any:port with address reuse and
        // join the group. Otherwise a plain unicast bind on the port.
        if (!string.IsNullOrWhiteSpace(_address) &&
            IPAddress.TryParse(_address, out var ip) && IsMulticast(ip))
        {
            var c = new UdpClient(AddressFamily.InterNetwork);
            c.Client.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.ReuseAddress, true);
            c.Client.Bind(new IPEndPoint(IPAddress.Any, _port));
            c.JoinMulticastGroup(ip);
            return c;
        }
        return new UdpClient(_port);
    }

    private static bool IsMulticast(IPAddress ip)
    {
        if (ip.AddressFamily != AddressFamily.InterNetwork) return false;
        byte first = ip.GetAddressBytes()[0];
        return first >= 224 && first <= 239; // 224.0.0.0 .. 239.255.255.255
    }

    private async Task ReceiveLoopAsync(CancellationToken ct)
    {
        var client = _client;
        if (client is null) return;
        while (!ct.IsCancellationRequested)
        {
            UdpReceiveResult result;
            try
            {
                result = await client.ReceiveAsync(ct).ConfigureAwait(false);
            }
            catch (OperationCanceledException) { break; }
            catch (ObjectDisposedException) { break; }
            catch (SocketException) { break; } // socket closed on Stop()
            catch (Exception ex)
            {
                ErrorRecorded?.Invoke(this, ex.Message);
                continue;
            }

            try
            {
                Handle(result.Buffer);
            }
            catch (Exception ex)
            {
                // A bad datagram must never kill the loop.
                ErrorRecorded?.Invoke(this, ex.Message);
            }
        }
    }

    private void Handle(byte[] datagram)
    {
        var msg = WsjtxProtocol.Parse(datagram);
        switch (msg)
        {
            case WsjtxStatus status:
                DialFrequencyHz = status.DialFrequencyHz;
                Mode = status.Mode;
                StatusReceived?.Invoke(this, status);
                break;

            case WsjtxDecode decode:
                DecodeReceived?.Invoke(this, Enrich(decode));
                break;

            case WsjtxClose:
                WsjtxClosed?.Invoke(this, EventArgs.Empty);
                break;
        }
    }

    private TrafficDecode Enrich(WsjtxDecode d)
    {
        var parsed = Ft8MessageParser.Parse(d.Message);
        ulong dial = DialFrequencyHz;
        double freqHz = dial > 0 ? dial + d.DeltaFrequencyHz : 0;
        string entity = parsed.Call is { Length: > 0 } ? DxccResolver.Resolve(parsed.Call) : "";
        return new TrafficDecode(
            TimeUtc: DateTime.UtcNow,
            Time: d.Time,
            Snr: d.Snr,
            DeltaTime: d.DeltaTime,
            AudioOffsetHz: d.DeltaFrequencyHz,
            DialFrequencyHz: dial,
            FrequencyHz: freqHz,
            // Prefer the readable mode from Status ("FT8"); the Decode message's own
            // mode is WSJT-X's cryptic submode char ("~" = FT8, "+" = FT4) — fall back
            // to it only if no Status has been seen yet.
            Mode: string.IsNullOrEmpty(Mode) ? d.Mode : Mode,
            Message: d.Message,
            IsCq: parsed.IsCq,
            Call: parsed.Call,
            Grid: parsed.Grid,
            Report: parsed.Report,
            Entity: entity);
    }

    public void Dispose() => Stop();
}

/// One decoded signal, enriched for display: WSJT-X's own fields plus the
/// computed RF frequency and the best-effort FT8 parse (CQ flag, station of
/// interest, grid/report, and that station's DXCC entity).
public readonly record struct TrafficDecode(
    DateTime TimeUtc,
    TimeSpan Time,
    int Snr,
    double DeltaTime,
    uint AudioOffsetHz,
    ulong DialFrequencyHz,
    double FrequencyHz,
    string Mode,
    string Message,
    bool IsCq,
    string? Call,
    string? Grid,
    string? Report,
    string Entity);

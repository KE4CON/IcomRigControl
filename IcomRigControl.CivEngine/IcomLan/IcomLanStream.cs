using System.Net;
using System.Net.Sockets;
using static IcomRigControl.CivEngine.IcomLan.IcomLanPackets;

namespace IcomRigControl.CivEngine.IcomLan;

/// <summary>
/// One UDP session of Icom's network remote protocol. The radio runs three of
/// them (control, CI-V, audio) and each needs the same housekeeping, which lives
/// here:
///   • the "are you there / I am here / are you ready / I am ready" handshake,
///   • a sequence number on every "tracked" packet, kept in a buffer so the radio
///     can ask for a resend,
///   • an idle packet every 100 ms when nothing else was sent,
///   • a ping every 500 ms, and an answer to every ping from the radio,
///   • a request to resend any packet of ours that the radio missed, and of theirs
///     that we missed.
/// Timings are wfview's (packettypes.h: IDLE_PERIOD 100, PING_PERIOD 500,
/// AREYOUTHERE_PERIOD 500); kappanhang uses the same handshake with slower,
/// equally accepted ping timing. Community sources — see IcomLanPackets.
///
/// Errors on the background loops are caught and reported through
/// <see cref="Error"/>; nothing here throws into the caller's loop.
/// </summary>
public sealed class IcomLanStream : IAsyncDisposable
{
    public static readonly TimeSpan IdlePeriod = TimeSpan.FromMilliseconds(100);
    public static readonly TimeSpan PingPeriod = TimeSpan.FromMilliseconds(500);
    public static readonly TimeSpan AreYouTherePeriod = TimeSpan.FromMilliseconds(500);
    /// Nothing heard from the radio for this long = the link is gone (wfview STALE_CONNECTION).
    public static readonly TimeSpan StaleAfter = TimeSpan.FromSeconds(15);
    private const int TxBufferSize = 500;      // wfview BUFSIZE
    private const int MaxMissingGap = 50;      // wfview MAX_MISSING
    private const int MaxRetransmitRange = 50;
    private const int RecentRxSize = 500;

    private readonly string _name;
    private readonly UdpClient _udp;
    private IPEndPoint? _remote;
    private readonly object _txLock = new();
    private readonly Dictionary<ushort, byte[]> _txBuffer = new();
    private readonly Queue<ushort> _txOrder = new();
    private ushort _sendSeq = 1;
    private ushort _pingSeq;
    private DateTime _lastTrackedSend = DateTime.MinValue;
    private readonly object _rxLock = new();
    private readonly HashSet<ushort> _recentRx = new();
    private readonly Queue<ushort> _recentRxOrder = new();
    private int _highestRx = -1;

    private CancellationTokenSource? _cts;
    private Task? _receiveTask;
    private Task? _housekeepingTask;
    private TaskCompletionSource<bool>? _iAmHere;
    private TaskCompletionSource<bool>? _iAmReady;
    private DateTime _lastHeard = DateTime.UtcNow;
    private bool _staleReported;
    private bool _disposed;

    /// Our session id and the radio's (opaque numbers each side echoes).
    public uint MyId { get; private set; }
    public uint RemoteId { get; private set; }
    /// The local UDP port this stream is bound to (announced to the radio).
    public int LocalPort { get; }
    public bool IsReady { get; private set; }

    /// Every packet that is not stream housekeeping (handshake, ping, retransmit
    /// request) is passed on here for the owner to interpret. Duplicates of a
    /// tracked packet already delivered are dropped.
    public event EventHandler<byte[]>? PacketReceived;
    /// A background error (socket failure, stale link). Never thrown.
    public event EventHandler<string>? Error;

    public IcomLanStream(string name, int localPort = 0)
    {
        _name = name;
        _udp = new UdpClient(new IPEndPoint(IPAddress.Any, localPort));
        IgnoreIcmpResets(_udp);
        LocalPort = ((IPEndPoint)_udp.Client.LocalEndPoint!).Port;
    }

    /// Windows reports an ICMP "port unreachable" as an exception on the next
    /// receive, which would end a UDP read loop for no reason. Turn that off.
    private static void IgnoreIcmpResets(UdpClient udp)
    {
        if (!OperatingSystem.IsWindows()) return;
        const int SIO_UDP_CONNRESET = -1744830452;
        try { udp.Client.IOControl(SIO_UDP_CONNRESET, new byte[] { 0 }, null); }
        catch (SocketException) { /* older Windows: nothing to turn off */ }
    }

    /// Run the handshake with the radio's port and start the background loops.
    /// Throws TimeoutException if the radio never answers.
    public async Task ConnectAsync(IPAddress radio, int remotePort, TimeSpan timeout, CancellationToken ct)
    {
        _remote = new IPEndPoint(radio, remotePort);
        MyId = MakeLocalId(LocalAddressToward(radio).GetAddressBytes(), LocalPort);
        _cts = CancellationTokenSource.CreateLinkedTokenSource(ct);
        _iAmHere = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        _iAmReady = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        _receiveTask = Task.Run(() => ReceiveLoopAsync(_cts.Token));

        using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(ct);
        timeoutCts.CancelAfter(timeout);
        try
        {
            // "Are you there?" every 500 ms until "I am here".
            while (!_iAmHere.Task.IsCompleted)
            {
                await SendRawAsync(BuildControl(TypeAreYouThere, 0, MyId, 0));
                await Task.WhenAny(_iAmHere.Task, Task.Delay(AreYouTherePeriod, timeoutCts.Token));
                if (!_iAmHere.Task.IsCompleted) timeoutCts.Token.ThrowIfCancellationRequested();
            }
            // "Are you ready?" (seq 1, untracked — both sources) until "I am ready".
            while (!_iAmReady.Task.IsCompleted)
            {
                await SendRawAsync(BuildControl(TypeAreYouReady, 1, MyId, RemoteId));
                await Task.WhenAny(_iAmReady.Task, Task.Delay(AreYouTherePeriod, timeoutCts.Token));
                if (!_iAmReady.Task.IsCompleted) timeoutCts.Token.ThrowIfCancellationRequested();
            }
        }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested)
        {
            throw new TimeoutException($"The radio did not answer on UDP port {remotePort} ({_name}). " +
                "Check the address, that Network Control is ON in the radio's menu, and that nothing else is connected.");
        }

        IsReady = true;
        _lastHeard = DateTime.UtcNow;
        _housekeepingTask = Task.Run(() => HousekeepingLoopAsync(_cts.Token));
    }

    /// Which local address the OS would use to reach the radio (for the session id).
    private static IPAddress LocalAddressToward(IPAddress radio)
    {
        try
        {
            using var probe = new Socket(radio.AddressFamily, SocketType.Dgram, ProtocolType.Udp);
            probe.Connect(radio, 9); // UDP connect sends nothing
            return ((IPEndPoint)probe.LocalEndPoint!).Address;
        }
        catch (SocketException)
        {
            return IPAddress.Loopback;
        }
    }

    /// Send a packet the radio may ask us to resend: stamp the next sequence
    /// number, keep a copy, send it.
    public Task SendTrackedAsync(byte[] packet)
    {
        lock (_txLock)
        {
            SetSequence(packet, _sendSeq);
            _txBuffer[_sendSeq] = packet;
            _txOrder.Enqueue(_sendSeq);
            while (_txOrder.Count > TxBufferSize)
                _txBuffer.Remove(_txOrder.Dequeue());
            _sendSeq++;
            _lastTrackedSend = DateTime.UtcNow;
        }
        return SendRawAsync(packet);
    }

    public async Task SendRawAsync(byte[] packet)
    {
        if (_remote == null || _disposed) return;
        try
        {
            await _udp.SendAsync(packet, packet.Length, _remote);
        }
        catch (Exception ex) when (ex is SocketException or ObjectDisposedException)
        {
            Error?.Invoke(this, $"{_name}: send failed — {ex.Message}");
        }
    }

    private async Task ReceiveLoopAsync(CancellationToken ct)
    {
        while (!ct.IsCancellationRequested)
        {
            UdpReceiveResult result;
            try
            {
                result = await _udp.ReceiveAsync(ct);
            }
            catch (OperationCanceledException) { break; }
            catch (ObjectDisposedException) { break; }
            catch (SocketException ex)
            {
                if (ct.IsCancellationRequested) break;
                Error?.Invoke(this, $"{_name}: receive failed — {ex.Message}");
                continue;
            }

            try
            {
                await HandleAsync(result.Buffer);
            }
            catch (Exception ex)
            {
                // Never let one odd packet end the session.
                Error?.Invoke(this, $"{_name}: could not handle a packet — {ex.Message}");
            }
        }
    }

    private async Task HandleAsync(byte[] p)
    {
        if (!TryReadHeader(p, out var h)) return;
        _lastHeard = DateTime.UtcNow;
        _staleReported = false;

        if (p.Length == ControlSize)
        {
            switch (h.Type)
            {
                case TypeIAmHere:
                    RemoteId = h.SentId;
                    _iAmHere?.TrySetResult(true);
                    return;
                case TypeAreYouReady:
                    _iAmReady?.TrySetResult(true);
                    return;
                case TypeRetransmit:
                    await ResendAsync(h.Seq, h.Seq);
                    return;
                case TypeDisconnect:
                    if (IsReady) Error?.Invoke(this, $"{_name}: the radio closed the connection.");
                    return;
            }
        }

        if (IsPing(p, out byte reply, out uint time))
        {
            if (reply == PingRequest)
                await SendRawAsync(BuildPing(h.Seq, MyId, RemoteId, PingReply, time));
            else if (h.Seq == _pingSeq)
                _pingSeq++;
            return;
        }

        if (h.Type == TypeRetransmit && p.Length > ControlSize)
        {
            foreach (var (first, last) in ParseRetransmitRanges(p))
                await ResendAsync(first, last);
            return;
        }

        if (p.Length == ControlSize && h.Type == TypeIdle)
        {
            if (h.Seq != 0) TrackIncoming(h.Seq);  // idles carry sequence numbers too
            return;
        }

        if (h.Type == TypeIdle && h.Seq != 0 && !TrackIncoming(h.Seq))
            return; // a duplicate we already handed on

        PacketReceived?.Invoke(this, p);
    }

    /// Note an incoming tracked sequence number. Returns false for a duplicate.
    /// Gaps are asked for once, right away (wfview asks up to four times on a
    /// timer; one ask is enough for CI-V, which the poll loop re-reads anyway).
    private bool TrackIncoming(ushort seq)
    {
        List<ushort>? missing = null;
        lock (_rxLock)
        {
            if (_recentRx.Contains(seq)) return false;
            _recentRx.Add(seq);
            _recentRxOrder.Enqueue(seq);
            while (_recentRxOrder.Count > RecentRxSize)
                _recentRx.Remove(_recentRxOrder.Dequeue());

            if (_highestRx >= 0)
            {
                int gap = (ushort)(seq - _highestRx);
                if (gap > 1 && gap <= MaxMissingGap)
                {
                    missing = new List<ushort>();
                    for (int i = 1; i < gap; i++)
                    {
                        ushort m = (ushort)(_highestRx + i);
                        if (!_recentRx.Contains(m)) missing.Add(m);
                    }
                }
                if (gap is > 0 and < 0x8000) _highestRx = seq;
            }
            else
            {
                _highestRx = seq;
            }
        }
        if (missing is { Count: > 0 })
            _ = RequestMissingAsync(missing);
        return true;
    }

    private Task RequestMissingAsync(List<ushort> missing)
    {
        if (missing.Count == 1)
            return SendRawAsync(BuildControl(TypeRetransmit, missing[0], MyId, RemoteId));
        var ranges = missing.Select(m => (m, m)).ToList();
        return SendRawAsync(BuildRetransmitRanges(ranges, MyId, RemoteId));
    }

    private async Task ResendAsync(ushort first, ushort last)
    {
        int count = 0;
        for (ushort s = first; ; s++)
        {
            byte[]? copy;
            lock (_txLock) _txBuffer.TryGetValue(s, out copy);
            // Not kept any more: answer with an idle carrying that sequence (both sources).
            await SendRawAsync(copy ?? BuildControl(TypeIdle, s, MyId, RemoteId));
            if (s == last || ++count >= MaxRetransmitRange) break;
        }
    }

    private async Task HousekeepingLoopAsync(CancellationToken ct)
    {
        var nextPing = DateTime.UtcNow;
        using var timer = new PeriodicTimer(IdlePeriod);
        try
        {
            while (await timer.WaitForNextTickAsync(ct))
            {
                var now = DateTime.UtcNow;
                bool idleDue;
                lock (_txLock) idleDue = now - _lastTrackedSend >= IdlePeriod;
                if (idleDue)
                    await SendTrackedAsync(BuildControl(TypeIdle, 0, MyId, RemoteId));

                if (now >= nextPing)
                {
                    nextPing = now + PingPeriod;
                    uint ms = (uint)DateTime.Now.TimeOfDay.TotalMilliseconds;
                    await SendRawAsync(BuildPing(_pingSeq, MyId, RemoteId, PingRequest, ms));
                }

                if (!_staleReported && now - _lastHeard > StaleAfter)
                {
                    _staleReported = true;
                    Error?.Invoke(this, $"{_name}: nothing heard from the radio for {StaleAfter.TotalSeconds:0} seconds.");
                }
            }
        }
        catch (OperationCanceledException) { /* closing */ }
        catch (Exception ex)
        {
            Error?.Invoke(this, $"{_name}: housekeeping stopped — {ex.Message}");
        }
    }

    /// Tell the radio this session is ending (sent twice, as kappanhang does, in
    /// case one is lost), then stop the loops and close the socket.
    public async ValueTask DisposeAsync()
    {
        if (_disposed) return;
        if (IsReady)
        {
            var bye = BuildControl(TypeDisconnect, 0, MyId, RemoteId);
            await SendRawAsync(bye);
            await SendRawAsync(bye);
        }
        _disposed = true;
        IsReady = false;
        _cts?.Cancel();
        _udp.Dispose();
        try
        {
            if (_receiveTask != null) await _receiveTask;
            if (_housekeepingTask != null) await _housekeepingTask;
        }
        catch (OperationCanceledException) { }
        _cts?.Dispose();
    }
}

using System.Net;
using System.Net.Sockets;
using static IcomRigControl.CivEngine.IcomLan.IcomLanPackets;

namespace IcomRigControl.CivEngine.IcomLan;

/// <summary>
/// ICivTransport over Icom's own network remote protocol — what RS-BA1 Version 2
/// uses to reach a radio's built-in LAN or Wi-Fi with no computer at the radio:
/// the IC-7300MK2's RJ45 port and the IC-705's Wi-Fi. (The original IC-7300 has
/// no network port; it stays on USB or the Phase 9 "Remote" mode.)
///
/// From Transceiver's point of view this is just another transport, like
/// SerialCivTransport and TcpCivTransport: CI-V frames in, CI-V frames out.
///
/// Sequence (community sources — see IcomLanPackets):
///  1. Control stream (UDP 50001): handshake, then log in with the radio's
///     Network User name and password (Menu › SET › Network › Network User1).
///  2. Confirm the token the radio returns; renew it every 60 s.
///  3. The radio describes itself (capabilities: name, CI-V address, id).
///  4. Ask it to open the CI-V and audio streams toward our two local ports;
///     it answers with its own CI-V and audio ports (normally 50002 / 50003).
///  5. CI-V stream: handshake, "open", then CI-V frames each way.
///  6. Audio stream: receive audio (16-bit PCM, 48 kHz) raised as AudioReceived;
///     transmit audio queued with EnqueueTxAudio and sent in real time, 20 ms a frame.
///
/// Nothing on the background loops throws: problems arrive on
/// <see cref="StatusChanged"/> and, if the link is gone, <see cref="ConnectionLost"/>.
/// UNVERIFIED until tested on the real radios (see CLAUDE.md, Waiting on real hardware).
/// </summary>
public sealed class IcomLanTransport : ICivTransport
{
    public static readonly TimeSpan StepTimeout = TimeSpan.FromSeconds(5);
    public static readonly TimeSpan TokenRenewPeriod = TimeSpan.FromSeconds(60); // both sources
    /// wfview re-sends "open" if no CI-V data arrives for 2 s (icomudpcivdata.cpp watchdog).
    public static readonly TimeSpan CivWatchdog = TimeSpan.FromSeconds(2);

    private readonly string _host;
    private readonly int _controlPort;
    private readonly string _user;
    private readonly string _password;
    private readonly string _computerName;
    private readonly StreamAudioRequest _audio;

    private IcomLanStream? _control;
    private IcomLanStream? _civ;
    private IcomLanStream? _audioStream;
    private CancellationTokenSource? _cts;
    private Task? _backgroundTask;
    private readonly SemaphoreSlim _writeGate = new(1, 1);
    private ushort _innerSeq;
    private ushort _tokRequest;
    private uint _token;
    private ushort _civSeq;
    private DateTime _lastCivData = DateTime.MinValue;
    private bool _lostReported;

    // Login-sequence waits, completed by the control stream's packet handler.
    private TaskCompletionSource<LoginResponse>? _loginReply;
    private TaskCompletionSource<RadioCapability>? _capabilities;
    private TaskCompletionSource<StatusPacket>? _status;

    public bool IsOpen { get; private set; }
    public event EventHandler<byte[]>? DataReceived;

    /// Progress and problems, in plain words, for the status line and log.
    public event EventHandler<string>? StatusChanged;
    /// The network link is gone (radio closed it, stopped answering, or refused the token).
    public event EventHandler<string>? ConnectionLost;
    /// Raw audio-stream packets (header included).
    public event EventHandler<byte[]>? AudioPacketReceived;
    /// Receive audio from the radio: 16-bit mono samples at <see cref="AudioSampleRateHz"/>.
    public event EventHandler<short[]>? AudioReceived;
    /// The receive-audio sample rate asked of the radio (48 kHz unless changed).
    public int AudioSampleRateHz => _audio.RxSampleRate;
    /// The transmit-audio sample rate the radio expects from us.
    public int TxAudioSampleRateHz => _audio.TxSampleRate;
    /// How much audio the radio buffers before it plays our transmit audio.
    public int TxAudioBufferMs => _audio.TxBufferMs;

    // ---- Transmit audio: a queue drained at real-time pace ----
    private static readonly TimeSpan TxFrame = TimeSpan.FromMilliseconds(20);
    private static readonly TimeSpan TxTick = TimeSpan.FromMilliseconds(5);
    private const int TxMaxCatchUpFrames = 5;
    // Send this many frames at once when sound starts, so small timer jitter on this
    // computer never empties the radio's buffer (60 ms, well inside its 150 ms).
    private const int TxPrefillFrames = 3;
    private readonly object _txLock = new();
    private readonly Queue<short> _txQueue = new();
    private TaskCompletionSource _txDrained = NewDrained(completed: true);
    private ushort _txAudioSeq;
    private Task? _txTask;

    private static TaskCompletionSource NewDrained(bool completed)
    {
        var t = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        if (completed) t.SetResult();
        return t;
    }

    /// Samples waiting to go to the radio.
    public int TxAudioQueuedSamples { get { lock (_txLock) return _txQueue.Count; } }

    /// Queues transmit audio (16-bit mono at <see cref="TxAudioSampleRateHz"/>). It goes to
    /// the radio at real-time pace. The caller keys and un-keys the radio; this only
    /// carries the sound. Nothing is sent while the transport is closed.
    public void EnqueueTxAudio(ReadOnlySpan<short> samples)
    {
        if (samples.IsEmpty || !_audio.TxEnable) return;
        lock (_txLock)
        {
            if (!IsOpen) return;
            foreach (short s in samples) _txQueue.Enqueue(s);
            if (_txDrained.Task.IsCompleted) _txDrained = NewDrained(completed: false);
        }
    }

    /// Drops any transmit audio not yet sent.
    public void ClearTxAudio()
    {
        lock (_txLock)
        {
            _txQueue.Clear();
            _txDrained.TrySetResult();
        }
    }

    /// Completes once every queued transmit sample has been sent (or dropped).
    public Task WaitForTxAudioSentAsync(CancellationToken ct = default)
    {
        Task t;
        lock (_txLock) t = _txDrained.Task;
        return t.WaitAsync(ct);
    }

    private async Task TxLoopAsync(CancellationToken ct)
    {
        int frameSamples = _audio.TxSampleRate * (int)TxFrame.TotalMilliseconds / 1000;
        int maxPerPacket = TxAudioMaxBytes / 2;
        var clock = new System.Diagnostics.Stopwatch();
        long framesSent = 0;
        using var timer = new PeriodicTimer(TxTick);
        try
        {
            while (await timer.WaitForNextTickAsync(ct))
            {
                if (TxAudioQueuedSamples == 0)
                {
                    clock.Reset(); // idle: the next sound starts a fresh timeline
                    framesSent = 0;
                    lock (_txLock) _txDrained.TrySetResult();
                    continue;
                }
                if (!clock.IsRunning) clock.Start();

                long due = (long)(clock.Elapsed / TxFrame) + TxPrefillFrames - framesSent;
                for (int f = 0; f < Math.Min(due, TxMaxCatchUpFrames); f++)
                {
                    short[] frame;
                    lock (_txLock)
                    {
                        int n = Math.Min(frameSamples, _txQueue.Count);
                        if (n == 0) break;
                        frame = new short[n];
                        for (int i = 0; i < n; i++) frame[i] = _txQueue.Dequeue();
                    }
                    framesSent++;
                    var stream = _audioStream;
                    if (stream is not { IsReady: true }) continue; // no audio link: drop, keep time
                    for (int off = 0; off < frame.Length; off += maxPerPacket)
                    {
                        int len = Math.Min(maxPerPacket, frame.Length - off);
                        await stream.SendTrackedAsync(BuildTxAudio(stream.MyId, stream.RemoteId, _txAudioSeq++,
                            frame.AsSpan(off, len)));
                    }
                }
                if (due > TxMaxCatchUpFrames) framesSent += due - TxMaxCatchUpFrames; // fell behind: skip ahead, don't burst
            }
        }
        catch (OperationCanceledException) { }
        catch (Exception ex)
        {
            Report("Network transmit audio stopped: " + ex.Message);
        }
        finally
        {
            ClearTxAudio();
        }
    }

    /// What the radio reported about itself after login.
    public string? RadioName { get; private set; }
    public byte? RadioCivAddress { get; private set; }
    /// "Connection type" string from the login reply (e.g. "FTTH", "WFVIEW").
    public string? ConnectionType { get; private set; }

    public IcomLanTransport(string host, string user, string password,
        int controlPort = DefaultControlPort, string computerName = "IcomRigCtl",
        StreamAudioRequest? audio = null)
    {
        if (string.IsNullOrWhiteSpace(host)) throw new ArgumentException("The radio's address is required.", nameof(host));
        if (string.IsNullOrEmpty(user)) throw new ArgumentException("The radio's network user name is required.", nameof(user));
        _host = host.Trim();
        _user = user;
        _password = password ?? "";
        _controlPort = controlPort;
        _computerName = computerName.Length > ComputerNameMaxLength ? computerName[..ComputerNameMaxLength] : computerName;
        _audio = audio ?? new StreamAudioRequest();
    }

    private void OnAudioPacket(object? sender, byte[] p)
    {
        AudioPacketReceived?.Invoke(this, p);
        if (AudioReceived == null || _audio.RxCodec != CodecPcm16Mono) return;
        if (TryParseAudioPcm16(p, out var samples) && samples.Length > 0)
            AudioReceived.Invoke(this, samples);
    }

    public async Task OpenAsync(CancellationToken ct = default)
    {
        if (IsOpen) return;
        try
        {
            await OpenCoreAsync(ct);
        }
        catch
        {
            await TearDownAsync(sendGoodbye: true);
            throw;
        }
    }

    private async Task OpenCoreAsync(CancellationToken ct)
    {
        var radioIp = await ResolveAsync(_host, ct);
        _cts = CancellationTokenSource.CreateLinkedTokenSource(ct);
        _loginReply = new(TaskCreationOptions.RunContinuationsAsynchronously);
        _capabilities = new(TaskCreationOptions.RunContinuationsAsynchronously);
        _status = new(TaskCreationOptions.RunContinuationsAsynchronously);
        _lostReported = false;

        // 1. Control stream + login.
        Report($"Connecting to {_host}:{_controlPort}…");
        _control = new IcomLanStream("control");
        _control.PacketReceived += OnControlPacket;
        _control.Error += OnStreamError;
        await _control.ConnectAsync(radioIp, _controlPort, StepTimeout, ct);

        _tokRequest = (ushort)Random.Shared.Next(1, 0x10000);
        await _control.SendTrackedAsync(BuildLogin(_control.MyId, _control.RemoteId, _innerSeq++, _tokRequest,
            _user, _password, _computerName));
        var login = await WaitAsync(_loginReply.Task, "the login reply", ct);
        if (login.BadCredentials)
            throw new UnauthorizedAccessException(
                "The radio rejected the network user name or password (Menu › SET › Network › Network User1).");
        _token = login.Token;
        ConnectionType = login.ConnectionType;

        // 2. Confirm the token.
        await _control.SendTrackedAsync(BuildToken(_control.MyId, _control.RemoteId, _innerSeq++, _tokRequest, _token, TokenConfirm));

        // 3. The radio describes itself.
        var radio = await WaitAsync(_capabilities.Task, "the radio's description", ct);
        RadioName = radio.Name;
        RadioCivAddress = radio.CivAddress;
        Report($"Logged in to {radio.Name} (CI-V address {radio.CivAddress:X2}h).");

        // 4. Bind our CI-V and audio ports first, so we can announce real ones.
        _civ = new IcomLanStream("CI-V");
        _audioStream = new IcomLanStream("audio");
        await _control.SendTrackedAsync(BuildStreamRequest(_control.MyId, _control.RemoteId, _innerSeq++, _tokRequest,
            _token, radio, _user, _audio, _civ.LocalPort, _audioStream.LocalPort));
        var status = await WaitAsync(_status.Task, "the stream reply", ct);
        if (status.Refused)
            throw new InvalidOperationException(
                "The radio refused the connection. Another program may be connected (RS-BA1, wfview), " +
                "or the radio needs a minute after the last session — wait, or restart the radio.");
        if (status.Disconnected)
            throw new InvalidOperationException("The radio closed the connection while opening its streams.");

        // 5. CI-V stream.
        _civ.PacketReceived += OnCivPacket;
        _civ.Error += OnStreamError;
        await _civ.ConnectAsync(radioIp, status.CivPort, StepTimeout, ct);
        await SendCivOpenAsync();

        // 6. Audio stream. A failure here must not cost the CI-V link.
        _audioStream.PacketReceived += OnAudioPacket;
        _audioStream.Error += OnStreamError;
        try
        {
            await _audioStream.ConnectAsync(radioIp, status.AudioPort, StepTimeout, ct);
        }
        catch (TimeoutException ex)
        {
            Report("Audio stream did not answer; radio control continues without network audio. " + ex.Message);
        }

        IsOpen = true;
        _lastCivData = DateTime.UtcNow;
        _backgroundTask = Task.Run(() => BackgroundLoopAsync(_cts.Token));
        if (_audio.TxEnable) _txTask = Task.Run(() => TxLoopAsync(_cts.Token));
        Report($"Connected to {radio.Name} over the network.");
    }

    private static async Task<IPAddress> ResolveAsync(string host, CancellationToken ct)
    {
        if (IPAddress.TryParse(host, out var ip)) return ip;
        var addresses = await Dns.GetHostAddressesAsync(host, ct);
        return addresses.FirstOrDefault(a => a.AddressFamily == AddressFamily.InterNetwork)
            ?? throw new InvalidOperationException($"Could not find an IPv4 address for \"{host}\".");
    }

    private static async Task<T> WaitAsync<T>(Task<T> task, string what, CancellationToken ct)
    {
        var done = await Task.WhenAny(task, Task.Delay(StepTimeout, ct));
        ct.ThrowIfCancellationRequested();
        if (done != task)
            throw new TimeoutException($"The radio did not send {what} within {StepTimeout.TotalSeconds:0} seconds.");
        return await task;
    }

    private void OnControlPacket(object? sender, byte[] p)
    {
        if (TryParseLoginResponse(p, out var login))
        {
            // Only the reply to OUR request counts (wfview checks the same).
            if (login.BadCredentials || login.TokRequest == _tokRequest)
                _loginReply?.TrySetResult(login);
            return;
        }
        if (TryParseTokenResponse(p, out var token))
        {
            if (token.RequestType == TokenRenew && !token.Ok && IsOpen)
                Report("The radio did not accept the session renewal; the link may drop.");
            return;
        }
        if (TryParseStatus(p, out var status))
        {
            if (_status is { Task.IsCompleted: false })
                _status.TrySetResult(status);
            else if (status.Disconnected)
                LoseConnection("The radio ended the network session.");
            return;
        }
        if (TryParseConnInfo(p, out var conn))
        {
            if (conn.Busy && !string.IsNullOrEmpty(conn.Computer) && conn.Computer != _computerName)
                Report($"The radio reports it is in use by \"{conn.Computer}\".");
            return;
        }
        if (TryParseCapabilities(p, out var radios))
            _capabilities?.TrySetResult(radios[0]); // a radio's own port lists only itself
    }

    private void OnCivPacket(object? sender, byte[] p)
    {
        var civ = TryGetCivPayload(p);
        if (civ == null || civ.Length == 0) return;
        _lastCivData = DateTime.UtcNow;
        try
        {
            DataReceived?.Invoke(this, civ);
        }
        catch (Exception ex)
        {
            Report("A CI-V handler failed: " + ex.Message);
        }
    }

    private void OnStreamError(object? sender, string message)
    {
        Report(message);
        if (IsOpen && (message.Contains("nothing heard") || message.Contains("closed the connection")))
            LoseConnection(message);
    }

    private void LoseConnection(string why)
    {
        if (_lostReported) return;
        _lostReported = true;
        IsOpen = false;
        ConnectionLost?.Invoke(this, why);
    }

    private void Report(string message) => StatusChanged?.Invoke(this, message);

    private Task SendCivOpenAsync()
    {
        if (_civ == null) return Task.CompletedTask;
        return _civ.SendTrackedAsync(BuildCivOpenClose(_civ.MyId, _civ.RemoteId, _civSeq++, open: true));
    }

    private async Task BackgroundLoopAsync(CancellationToken ct)
    {
        var nextRenew = DateTime.UtcNow + TokenRenewPeriod;
        using var timer = new PeriodicTimer(TimeSpan.FromMilliseconds(250));
        try
        {
            while (await timer.WaitForNextTickAsync(ct))
            {
                var now = DateTime.UtcNow;
                if (_control != null && now >= nextRenew)
                {
                    nextRenew = now + TokenRenewPeriod;
                    await _control.SendTrackedAsync(BuildToken(_control.MyId, _control.RemoteId, _innerSeq++,
                        _tokRequest, _token, TokenRenew));
                }
                if (now - _lastCivData > CivWatchdog)
                {
                    _lastCivData = now; // re-ask at most once per watchdog period
                    await SendCivOpenAsync();
                }
            }
        }
        catch (OperationCanceledException) { }
        catch (Exception ex)
        {
            Report("Network background task stopped: " + ex.Message);
        }
    }

    public async Task WriteAsync(byte[] data, CancellationToken ct = default)
    {
        if (!IsOpen || _civ == null)
            throw new InvalidOperationException("Transport is not open.");
        await _writeGate.WaitAsync(ct);
        try
        {
            await _civ.SendTrackedAsync(BuildCivData(_civ.MyId, _civ.RemoteId, _civSeq++, data));
        }
        finally
        {
            _writeGate.Release();
        }
    }

    public Task CloseAsync() => TearDownAsync(sendGoodbye: true);

    private async Task TearDownAsync(bool sendGoodbye)
    {
        bool wasOpen = IsOpen;
        IsOpen = false;
        _cts?.Cancel();
        if (_backgroundTask != null)
        {
            try { await _backgroundTask; } catch (OperationCanceledException) { }
            _backgroundTask = null;
        }
        if (_txTask != null)
        {
            try { await _txTask; } catch (OperationCanceledException) { }
            _txTask = null;
        }
        ClearTxAudio();

        if (sendGoodbye)
        {
            if (wasOpen && _civ is { IsReady: true })
                await _civ.SendTrackedAsync(BuildCivOpenClose(_civ.MyId, _civ.RemoteId, _civSeq++, open: false));
            if (_control is { IsReady: true } && _token != 0)
                await _control.SendTrackedAsync(BuildToken(_control.MyId, _control.RemoteId, _innerSeq++,
                    _tokRequest, _token, TokenRemove));
        }

        if (_audioStream != null) await _audioStream.DisposeAsync();
        if (_civ != null) await _civ.DisposeAsync();
        if (_control != null) await _control.DisposeAsync();
        _audioStream = null;
        _civ = null;
        _control = null;
        _token = 0;
        _cts?.Dispose();
        _cts = null;
    }

    public async ValueTask DisposeAsync() => await CloseAsync();
}

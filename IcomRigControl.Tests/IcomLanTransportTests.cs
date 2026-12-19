using System.Buffers.Binary;
using System.Collections.Concurrent;
using System.Net;
using System.Net.Sockets;
using IcomRigControl.CivEngine.IcomLan;
using Xunit;
using static IcomRigControl.CivEngine.IcomLan.IcomLanPackets;

namespace IcomRigControl.Tests;

/// <summary>
/// The network transport against a fake radio on loopback that answers the way
/// the captured IC-705 traffic and wfview's client code say a real radio does.
/// It proves our side of the conversation is complete and in order; it cannot
/// prove the radio accepts it — that is the hardware test.
/// </summary>
[Collection("SerialIo")]
public class IcomLanTransportTests
{
    private static readonly byte[] ReadFrequency = { 0xFE, 0xFE, 0xB6, 0xE0, 0x03, 0xFD };
    private static readonly byte[] FrequencyReply = { 0xFE, 0xFE, 0xE0, 0xB6, 0x03, 0x00, 0x00, 0x07, 0x14, 0x00, 0xFD };

    [Fact]
    public async Task Open_LogsIn_OpensCivStream_AndReportsTheRadio()
    {
        await using var radio = new FakeIcomRadio("admin", "secret");
        var transport = new IcomLanTransport("127.0.0.1", "admin", "secret", radio.ControlPort);

        await transport.OpenAsync();

        Assert.True(transport.IsOpen);
        Assert.Equal("IC-7300MK2", transport.RadioName);
        Assert.Equal((byte)0xB6, transport.RadioCivAddress);
        Assert.True(await radio.WaitForAsync(() => radio.CivOpenMagic == CivOpenMagic));
        Assert.Equal(new[] { TokenConfirm }, radio.TokenTypes.ToArray());
        await transport.CloseAsync();
    }

    [Fact]
    public async Task Write_SendsTheExactCivFrame_AndTheReplyComesBack()
    {
        await using var radio = new FakeIcomRadio("admin", "secret");
        var transport = new IcomLanTransport("127.0.0.1", "admin", "secret", radio.ControlPort);
        var received = new ConcurrentQueue<byte[]>();
        transport.DataReceived += (_, d) => received.Enqueue(d);
        await transport.OpenAsync();

        await transport.WriteAsync(ReadFrequency);

        Assert.True(await radio.WaitForAsync(() => radio.CivFromClient.Any(f => f.SequenceEqual(ReadFrequency))));
        Assert.True(await radio.WaitForAsync(() => received.Any(f => f.SequenceEqual(FrequencyReply))));
        await transport.CloseAsync();
    }

    [Fact]
    public async Task WrongPassword_Throws_AndLeavesTransportClosed()
    {
        await using var radio = new FakeIcomRadio("admin", "secret");
        var transport = new IcomLanTransport("127.0.0.1", "admin", "wrong", radio.ControlPort);

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => transport.OpenAsync());
        Assert.False(transport.IsOpen);
    }

    [Fact]
    public async Task RadioRefusesStream_ThrowsWithAPlainReason()
    {
        await using var radio = new FakeIcomRadio("admin", "secret") { RefuseStream = true };
        var transport = new IcomLanTransport("127.0.0.1", "admin", "secret", radio.ControlPort);

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() => transport.OpenAsync());
        Assert.Contains("refused", ex.Message);
        Assert.False(transport.IsOpen);
    }

    [Fact]
    public async Task NoRadio_TimesOut()
    {
        int deadPort;
        using (var u = new UdpClient(new IPEndPoint(IPAddress.Loopback, 0)))
            deadPort = ((IPEndPoint)u.Client.LocalEndPoint!).Port;
        var transport = new IcomLanTransport("127.0.0.1", "admin", "secret", deadPort);

        await Assert.ThrowsAsync<TimeoutException>(() => transport.OpenAsync());
        Assert.False(transport.IsOpen);
    }

    [Fact]
    public async Task RadioAsksForAResend_GetsTheSameBytes()
    {
        await using var radio = new FakeIcomRadio("admin", "secret");
        var transport = new IcomLanTransport("127.0.0.1", "admin", "secret", radio.ControlPort);
        await transport.OpenAsync();
        await transport.WriteAsync(ReadFrequency);
        Assert.True(await radio.WaitForAsync(() => radio.CivPackets.Any(p => TryGetCivPayload(p) is { } c && c.SequenceEqual(ReadFrequency))));
        var original = radio.CivPackets.First(p => TryGetCivPayload(p) is { } c && c.SequenceEqual(ReadFrequency));
        ushort seq = BinaryPrimitives.ReadUInt16LittleEndian(original.AsSpan(6));
        int before = radio.CivPackets.Count(p => p.SequenceEqual(original));

        await radio.RequestCivResendAsync(seq);

        Assert.True(await radio.WaitForAsync(() => radio.CivPackets.Count(p => p.SequenceEqual(original)) > before));
        await transport.CloseAsync();
    }

    [Fact]
    public async Task Close_SaysGoodbyeOnEveryStream()
    {
        await using var radio = new FakeIcomRadio("admin", "secret");
        var transport = new IcomLanTransport("127.0.0.1", "admin", "secret", radio.ControlPort);
        await transport.OpenAsync();

        await transport.CloseAsync();

        Assert.False(transport.IsOpen);
        Assert.True(await radio.WaitForAsync(() => radio.CivOpenMagic == CivCloseMagic));
        Assert.True(await radio.WaitForAsync(() => radio.TokenTypes.Contains(TokenRemove)));
        Assert.True(await radio.WaitForAsync(() => radio.DisconnectsSeen >= 3));
    }

    [Fact]
    public async Task RadioEndsTheSession_RaisesConnectionLost()
    {
        await using var radio = new FakeIcomRadio("admin", "secret");
        var transport = new IcomLanTransport("127.0.0.1", "admin", "secret", radio.ControlPort);
        string? lost = null;
        transport.ConnectionLost += (_, why) => lost = why;
        await transport.OpenAsync();

        await radio.SendDisconnectStatusAsync();

        Assert.True(await radio.WaitForAsync(() => lost != null));
        Assert.False(transport.IsOpen);
        await transport.CloseAsync();
    }

    [Fact]
    public async Task ReceiveAudio_ArrivesAsSamples_AtTheRequestedRate()
    {
        await using var radio = new FakeIcomRadio("admin", "secret");
        var transport = new IcomLanTransport("127.0.0.1", "admin", "secret", radio.ControlPort);
        var got = new ConcurrentQueue<short[]>();
        transport.AudioReceived += (_, s) => got.Enqueue(s);
        await transport.OpenAsync();

        var block = new short[] { 0, 1000, -1000, short.MaxValue, short.MinValue, 7 };
        await radio.SendAudioAsync(1, block);
        await radio.SendAudioAsync(2, block);

        Assert.True(await radio.WaitForAsync(() => got.Count >= 2));
        Assert.Equal(block, got.ToArray()[0]);
        Assert.Equal(48000, transport.AudioSampleRateHz);
        await transport.CloseAsync();
    }

    [Fact]
    public async Task ReceiveAudio_ADuplicatePacket_IsPassedOnOnce()
    {
        await using var radio = new FakeIcomRadio("admin", "secret");
        var transport = new IcomLanTransport("127.0.0.1", "admin", "secret", radio.ControlPort);
        int count = 0;
        transport.AudioReceived += (_, _) => Interlocked.Increment(ref count);
        await transport.OpenAsync();

        var block = new short[] { 1, 2, 3, 4, 5, 6 };
        await radio.SendAudioAsync(5, block);
        await radio.SendAudioAsync(5, block); // a resent copy
        await radio.SendAudioAsync(6, block);

        Assert.True(await radio.WaitForAsync(() => Volatile.Read(ref count) >= 2));
        await Task.Delay(300);
        Assert.Equal(2, Volatile.Read(ref count));
        await transport.CloseAsync();
    }

    [Fact]
    public async Task TransmitAudio_GoesOutIn20msFrames_AtRealTimePace()
    {
        await using var radio = new FakeIcomRadio("admin", "secret");
        var transport = new IcomLanTransport("127.0.0.1", "admin", "secret", radio.ControlPort);
        await transport.OpenAsync();

        var oneSecond = Enumerable.Range(0, 48000).Select(i => (short)(i % 1000)).ToArray();
        var started = DateTime.UtcNow;
        transport.EnqueueTxAudio(oneSecond);
        await transport.WaitForTxAudioSentAsync().WaitAsync(TimeSpan.FromSeconds(10));
        var took = DateTime.UtcNow - started;

        Assert.True(await radio.WaitForAsync(() => radio.AudioFromClient.Count >= 100));
        var packets = radio.AudioFromClient.Select(a => a.Packet).ToArray();
        // 50 frames of 960 samples, each as 1364 + 556 bytes (kappanhang's sizes).
        Assert.Equal(100, packets.Length);
        Assert.All(packets, p => Assert.Contains(p.Length, new[] { 0x18 + 1364, 0x18 + 556 }));
        // Send-seq counts up by one per packet, big-endian.
        var seqs = packets.Select(p => BinaryPrimitives.ReadUInt16BigEndian(p.AsSpan(0x12))).ToArray();
        Assert.Equal(Enumerable.Range(seqs[0], 100).Select(i => (ushort)i), seqs);
        // Every sample arrives, in order.
        var all = packets.SelectMany(p => { Assert.True(TryParseAudioPcm16(p, out var s)); return s; }).ToArray();
        Assert.Equal(oneSecond, all);
        // Paced, not dumped: one second of sound takes most of a second (60 ms are sent up front).
        Assert.InRange(took, TimeSpan.FromMilliseconds(850), TimeSpan.FromSeconds(3));
        await transport.CloseAsync();
    }

    [Fact]
    public async Task TransmitAudio_Clear_DropsWhatIsNotSentYet()
    {
        await using var radio = new FakeIcomRadio("admin", "secret");
        var transport = new IcomLanTransport("127.0.0.1", "admin", "secret", radio.ControlPort);
        await transport.OpenAsync();

        transport.EnqueueTxAudio(new short[48000 * 5]);
        Assert.True(await radio.WaitForAsync(() => !radio.AudioFromClient.IsEmpty));
        transport.ClearTxAudio();
        await transport.WaitForTxAudioSentAsync().WaitAsync(TimeSpan.FromSeconds(2));
        Assert.Equal(0, transport.TxAudioQueuedSamples);
        await Task.Delay(300);
        Assert.True(radio.AudioFromClient.Count < 40, $"{radio.AudioFromClient.Count} packets sent after clearing");
        await transport.CloseAsync();
    }

    [Fact]
    public void TransmitAudio_WhileClosed_IsIgnored()
    {
        var transport = new IcomLanTransport("10.0.0.5", "admin", "pw");
        transport.EnqueueTxAudio(new short[960]);
        Assert.Equal(0, transport.TxAudioQueuedSamples);
        Assert.True(transport.WaitForTxAudioSentAsync().IsCompleted);
    }

    [Fact]
    public void Constructor_RequiresAddressAndUser()
    {
        Assert.Throws<ArgumentException>(() => new IcomLanTransport("", "admin", "pw"));
        Assert.Throws<ArgumentException>(() => new IcomLanTransport("10.0.0.5", "", "pw"));
    }

    /// <summary>A minimal radio: control, CI-V and audio UDP ports on loopback.</summary>
    private sealed class FakeIcomRadio : IAsyncDisposable
    {
        private readonly string _user, _password;
        private readonly UdpClient _control = new(new IPEndPoint(IPAddress.Loopback, 0));
        private readonly UdpClient _civ = new(new IPEndPoint(IPAddress.Loopback, 0));
        private readonly UdpClient _audio = new(new IPEndPoint(IPAddress.Loopback, 0));
        private readonly CancellationTokenSource _cts = new();
        private readonly List<Task> _loops = new();
        private IPEndPoint? _controlClient, _civClient, _audioClient;
        private uint _controlClientId, _civClientId, _audioClientId;
        private const uint RadioId = 0x7B7BB2E6;
        private const uint Token = 0xDE3B8212;
        private int _sendSeq = 1;

        public int ControlPort => ((IPEndPoint)_control.Client.LocalEndPoint!).Port;
        private int CivPort => ((IPEndPoint)_civ.Client.LocalEndPoint!).Port;
        private int AudioPort => ((IPEndPoint)_audio.Client.LocalEndPoint!).Port;
        public bool RefuseStream { get; init; }
        public ConcurrentQueue<byte> TokenTypes { get; } = new();
        public ConcurrentQueue<byte[]> CivFromClient { get; } = new();
        public ConcurrentQueue<byte[]> CivPackets { get; } = new();
        public ConcurrentQueue<(DateTime At, byte[] Packet)> AudioFromClient { get; } = new();
        public byte? CivOpenMagic { get; private set; }
        private int _disconnects;
        public int DisconnectsSeen => _disconnects;

        public FakeIcomRadio(string user, string password)
        {
            _user = user;
            _password = password;
            _loops.Add(Task.Run(() => LoopAsync(_control, OnControlAsync)));
            _loops.Add(Task.Run(() => LoopAsync(_civ, OnCivAsync)));
            _loops.Add(Task.Run(() => LoopAsync(_audio, async (p, from) =>
            {
                _audioClient = from;
                if (TryReadHeader(p, out var h)) _audioClientId = h.SentId;
                if (await HandshakeAsync(_audio, p, from)) return;
                if (p.Length > AudioHeaderSize && h.Type == TypeIdle && !IsPing(p, out _, out _))
                    AudioFromClient.Enqueue((DateTime.UtcNow, p));
            })));
        }

        public async Task<bool> WaitForAsync(Func<bool> condition)
        {
            var until = DateTime.UtcNow.AddSeconds(10);
            while (DateTime.UtcNow < until)
            {
                if (condition()) return true;
                await Task.Delay(20);
            }
            return condition();
        }

        private async Task LoopAsync(UdpClient udp, Func<byte[], IPEndPoint, Task> handle)
        {
            while (!_cts.IsCancellationRequested)
            {
                try
                {
                    var r = await udp.ReceiveAsync(_cts.Token);
                    await handle(r.Buffer, r.RemoteEndPoint);
                }
                catch (OperationCanceledException) { return; }
                catch (ObjectDisposedException) { return; }
                catch (SocketException) { }
            }
        }

        /// Answers the shared handshake; true if the packet was handshake traffic.
        private async Task<bool> HandshakeAsync(UdpClient udp, byte[] p, IPEndPoint from)
        {
            if (!TryReadHeader(p, out var h) || p.Length != ControlSize) return false;
            if (h.Type == TypeAreYouThere)
            {
                await udp.SendAsync(BuildControl(TypeIAmHere, 0, RadioId, h.SentId), from);
                return true;
            }
            if (h.Type == TypeAreYouReady)
            {
                await udp.SendAsync(BuildControl(TypeAreYouReady, 1, RadioId, h.SentId), from);
                return true;
            }
            if (h.Type == TypeDisconnect)
            {
                Interlocked.Increment(ref _disconnects);
                return true;
            }
            return h.Type == TypeIdle;
        }

        private async Task OnControlAsync(byte[] p, IPEndPoint from)
        {
            _controlClient = from;
            if (await HandshakeAsync(_control, p, from)) return;
            if (!TryReadHeader(p, out var h)) return;
            _controlClientId = h.SentId;

            if (p.Length == LoginSize)
            {
                bool ok = p.AsSpan(0x40, 16).SequenceEqual(IcomLanPasscode.Encode(_user))
                       && p.AsSpan(0x50, 16).SequenceEqual(IcomLanPasscode.Encode(_password));
                var reply = BuildControl(TypeIdle, 0, RadioId, h.SentId);
                Array.Resize(ref reply, LoginResponseSize);
                BinaryPrimitives.WriteUInt32LittleEndian(reply, LoginResponseSize);
                reply[0x14] = ReplyFromRadio;
                p.AsSpan(0x1a, 2).CopyTo(reply.AsSpan(0x1a));       // echo the token request
                BinaryPrimitives.WriteUInt32LittleEndian(reply.AsSpan(0x1c), Token);
                if (!ok) BinaryPrimitives.WriteUInt32LittleEndian(reply.AsSpan(0x30), ErrorBadCredentials);
                "FTTH"u8.CopyTo(reply.AsSpan(0x40));
                await _control.SendAsync(reply, from);
            }
            else if (p.Length == TokenSize)
            {
                byte type = p[0x15];
                TokenTypes.Enqueue(type);
                var reply = (byte[])p.Clone();
                BinaryPrimitives.WriteUInt32LittleEndian(reply.AsSpan(0x08), RadioId);
                BinaryPrimitives.WriteUInt32LittleEndian(reply.AsSpan(0x0c), h.SentId);
                reply[0x14] = ReplyFromRadio;
                await _control.SendAsync(reply, from);
                if (type == TokenConfirm)
                    await _control.SendAsync(Capabilities(h.SentId), from);
            }
            else if (p.Length == ConnInfoSize)
            {
                var status = BuildControl(TypeIdle, 0, RadioId, h.SentId);
                Array.Resize(ref status, StatusSize);
                BinaryPrimitives.WriteUInt32LittleEndian(status, StatusSize);
                if (RefuseStream)
                    BinaryPrimitives.WriteUInt32LittleEndian(status.AsSpan(0x30), ErrorRefused);
                BinaryPrimitives.WriteUInt16BigEndian(status.AsSpan(0x42), (ushort)CivPort);
                BinaryPrimitives.WriteUInt16BigEndian(status.AsSpan(0x46), (ushort)AudioPort);
                await _control.SendAsync(status, from);
            }
        }

        private static byte[] Capabilities(uint clientId)
        {
            var p = BuildControl(TypeIdle, 0, RadioId, clientId);
            Array.Resize(ref p, CapabilitiesHeaderSize + RadioCapabilitySize);
            BinaryPrimitives.WriteUInt32LittleEndian(p, (uint)p.Length);
            int r = CapabilitiesHeaderSize;
            for (int i = 0; i < 16; i++) p[r + i] = (byte)(0xA0 + i);
            "IC-7300MK2"u8.CopyTo(p.AsSpan(r + 0x10));
            "ICOM_VAUDIO"u8.CopyTo(p.AsSpan(r + 0x30));
            p[r + 0x52] = 0xB6;
            return p;
        }

        private async Task OnCivAsync(byte[] p, IPEndPoint from)
        {
            _civClient = from;
            CivPackets.Enqueue(p);
            if (await HandshakeAsync(_civ, p, from)) return;
            if (!TryReadHeader(p, out var h)) return;
            _civClientId = h.SentId;
            if (p.Length == OpenCloseSize && p[0x10] == 0xC0)
            {
                CivOpenMagic = p[0x15];
                return;
            }
            var civ = TryGetCivPayload(p);
            if (civ == null) return;
            CivFromClient.Enqueue(civ);
            if (civ.SequenceEqual(ReadFrequency))
            {
                var reply = BuildCivData(RadioId, h.SentId, 1, FrequencyReply);
                SetSequence(reply, (ushort)Interlocked.Increment(ref _sendSeq));
                await _civ.SendAsync(reply, from);
            }
        }

        public async Task RequestCivResendAsync(ushort seq) =>
            await _civ.SendAsync(BuildControl(TypeRetransmit, seq, RadioId, _civClientId), _civClient!);

        /// One receive-audio packet shaped like kappanhang's captured ones: the 16-byte
        /// header, ident 0x0080, send-seq, unused, data length (big-endian), then
        /// little-endian 16-bit samples.
        public async Task SendAudioAsync(ushort seq, short[] samples)
        {
            var p = BuildControl(TypeIdle, seq, RadioId, _audioClientId);
            Array.Resize(ref p, AudioHeaderSize + samples.Length * 2);
            BinaryPrimitives.WriteUInt32LittleEndian(p, (uint)p.Length);
            p[0x10] = 0x80;
            BinaryPrimitives.WriteUInt16BigEndian(p.AsSpan(0x12), seq);
            BinaryPrimitives.WriteUInt16BigEndian(p.AsSpan(0x16), (ushort)(samples.Length * 2));
            for (int i = 0; i < samples.Length; i++)
                BinaryPrimitives.WriteInt16LittleEndian(p.AsSpan(AudioHeaderSize + i * 2), samples[i]);
            await _audio.SendAsync(p, _audioClient!);
        }

        public async Task SendDisconnectStatusAsync()
        {
            var status = BuildControl(TypeIdle, 0, RadioId, _controlClientId);
            Array.Resize(ref status, StatusSize);
            BinaryPrimitives.WriteUInt32LittleEndian(status, StatusSize);
            status[0x40] = 0x01;
            await _control.SendAsync(status, _controlClient!);
        }

        public async ValueTask DisposeAsync()
        {
            _cts.Cancel();
            _control.Dispose();
            _civ.Dispose();
            _audio.Dispose();
            try { await Task.WhenAll(_loops); } catch { }
            _cts.Dispose();
        }
    }
}

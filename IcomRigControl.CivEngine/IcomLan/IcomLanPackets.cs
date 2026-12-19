using System.Buffers.Binary;
using System.Text;

namespace IcomRigControl.CivEngine.IcomLan;

/// <summary>
/// Byte layouts of Icom's network remote protocol — the UDP protocol that RS-BA1
/// Version 2 uses to reach a radio's own LAN / Wi-Fi port (IC-7300MK2 RJ45,
/// IC-705 Wi-Fi). Pure builders and parsers: no sockets, so every layout is
/// unit-tested byte for byte.
///
/// SOURCES (community — Icom has never published this protocol). Every layout here
/// was read from BOTH of two independent reverse-engineering projects and only
/// used where they agree:
///   • wfview — include/packettypes.h, src/radio/icomudp*.cpp (GPLv3, the same
///     license as IcomRigControl; gitlab.com/eliggett/wfview). wfview ships a
///     profile for the IC-7300MK2 with LAN enabled.
///   • kappanhang — controlstream.go, streamcommon.go, pkt0.go, pkt7.go,
///     serialstream.go (MIT; github.com/nonoo/kappanhang), written for the IC-705.
/// Where the two differ, the choice and the reason are noted beside the field, and
/// the item is listed as Unverified in CLAUDE.md until it is confirmed on the
/// real IC-7300MK2 and IC-705.
///
/// Every packet starts with a 16-byte header, little-endian:
///   0x00 u32 total length · 0x04 u16 type · 0x06 u16 sequence ·
///   0x08 u32 sender id · 0x0C u32 receiver id
/// The ids are opaque session numbers each side picks and the other echoes.
/// </summary>
public static class IcomLanPackets
{
    // ── Default UDP ports (changeable in the radio's Network menu) ──────────
    public const int DefaultControlPort = 50001;
    public const int DefaultCivPort = 50002;
    public const int DefaultAudioPort = 50003;

    // ── Header ─────────────────────────────────────────────────────────────
    public const int HeaderSize = 0x10;
    private const int OffLength = 0x00;
    private const int OffType = 0x04;
    private const int OffSeq = 0x06;
    private const int OffSentId = 0x08;
    private const int OffRcvdId = 0x0C;

    // ── Header "type" values ───────────────────────────────────────────────
    public const ushort TypeIdle = 0x00;          // idle / data
    public const ushort TypeRetransmit = 0x01;    // "please resend" request
    public const ushort TypeAreYouThere = 0x03;
    public const ushort TypeIAmHere = 0x04;
    public const ushort TypeDisconnect = 0x05;
    public const ushort TypeAreYouReady = 0x06;   // also the "I am ready" answer
    public const ushort TypePing = 0x07;

    // ── Fixed packet sizes ─────────────────────────────────────────────────
    public const int ControlSize = 0x10;
    public const int PingSize = 0x15;
    public const int OpenCloseSize = 0x16;
    public const int TokenSize = 0x40;
    public const int StatusSize = 0x50;
    public const int LoginResponseSize = 0x60;
    public const int LoginSize = 0x80;
    public const int ConnInfoSize = 0x90;
    public const int CapabilitiesHeaderSize = 0x42;
    public const int RadioCapabilitySize = 0x66;
    public const int CivHeaderSize = 0x15;

    // ── Inner "request" fields of login/token/stream packets ───────────────
    private const int OffPayloadSize = 0x10;   // u32 big-endian: length - 0x10
    private const int OffRequestReply = 0x14;  // 01 = request (from us), 02 = reply
    private const int OffRequestType = 0x15;
    private const int OffInnerSeq = 0x16;      // u16 big-endian
    private const int OffTokRequest = 0x1A;
    private const int OffToken = 0x1C;
    private const int OffGuid = 0x20;          // 16 bytes (or commoncap + MAC)
    private const int OffResetCap = 0x24;      // token packet only
    private const int OffError = 0x30;         // u32 in replies

    public const byte RequestFromClient = 0x01;
    public const byte ReplyFromRadio = 0x02;

    /// Token packet request types.
    public const byte TokenRemove = 0x01;
    public const byte TokenConfirm = 0x02;
    public const byte TokenRenew = 0x05;
    public const byte StreamRequestType = 0x03;

    // Login packet fields
    private const int OffLoginUser = 0x40;
    private const int OffLoginPassword = 0x50;
    private const int OffLoginName = 0x60;
    public const int ComputerNameMaxLength = 16;

    // Login reply
    public const uint ErrorBadCredentials = 0xFEFFFFFF; // reads ff ff ff fe on the wire
    public const uint ErrorRefused = 0xFFFFFFFF;
    private const int OffLoginConnectionType = 0x40;

    // Status packet
    private const int OffStatusDisconnected = 0x40;
    private const int OffStatusCivPort = 0x42;    // u16 big-endian
    private const int OffStatusAudioPort = 0x46;  // u16 big-endian

    // Stream request (conninfo) fields — "send" layout
    private const int OffConnName = 0x40;         // 32 bytes, radio name from capabilities
    private const int OffConnUser = 0x60;
    private const int OffConnRxEnable = 0x70;
    private const int OffConnTxEnable = 0x71;
    private const int OffConnRxCodec = 0x72;
    private const int OffConnTxCodec = 0x73;
    private const int OffConnRxSample = 0x74;     // u32 big-endian
    private const int OffConnTxSample = 0x78;
    private const int OffConnCivPort = 0x7C;
    private const int OffConnAudioPort = 0x80;
    private const int OffConnTxBuffer = 0x84;
    private const int OffConnConvert = 0x88;
    // Stream (conninfo) fields — "receive" layout, the radio's "who is using me"
    private const int OffConnBusy = 0x60;
    private const int OffConnComputer = 0x64;

    /// Radios that report this "common capability" are addressed by MAC address
    /// rather than by their 16-byte GUID (wfview: commoncap == 0x8010).
    public const ushort CommonCapUsesMac = 0x8010;

    // Ping fields
    private const int OffPingReply = 0x10;
    private const int OffPingTime = 0x11;
    public const byte PingRequest = 0x00;
    public const byte PingReply = 0x01;

    // CI-V data / open-close fields
    private const int OffCivMarker = 0x10;
    public const byte CivDataMarker = 0xC1;
    private const int OffCivLength = 0x11;        // u16 little-endian
    private const int OffCivSendSeq = 0x13;       // u16 BIG-endian
    private const int OffOpenCloseMagic = 0x15;
    public const ushort OpenCloseData = 0x01C0;   // wire bytes c0 01 (both sources)

    /// Magic byte that asks the radio to start the CI-V stream.
    /// DISAGREEMENT: wfview sends 0x04, kappanhang 0x05. wfview's value is used
    /// because wfview is the actively maintained project and lists the
    /// IC-7300MK2 (LAN) as supported; pending real-hardware confirmation.
    public const byte CivOpenMagic = 0x04;
    public const byte CivCloseMagic = 0x00;

    /// The value wfview places at 0x24 of every token packet (kappanhang leaves it 0).
    public const ushort TokenResetCap = 0x0798;

    // Audio codec codes (wfview's audio setup list). 0x04 = 16-bit linear PCM, mono.
    public const byte CodecPcm16Mono = 0x04;

    // ── Header helpers ─────────────────────────────────────────────────────

    public readonly record struct Header(uint Length, ushort Type, ushort Seq, uint SentId, uint RcvdId);

    public static bool TryReadHeader(ReadOnlySpan<byte> p, out Header header)
    {
        header = default;
        if (p.Length < HeaderSize) return false;
        header = new Header(
            BinaryPrimitives.ReadUInt32LittleEndian(p[OffLength..]),
            BinaryPrimitives.ReadUInt16LittleEndian(p[OffType..]),
            BinaryPrimitives.ReadUInt16LittleEndian(p[OffSeq..]),
            BinaryPrimitives.ReadUInt32LittleEndian(p[OffSentId..]),
            BinaryPrimitives.ReadUInt32LittleEndian(p[OffRcvdId..]));
        return true;
    }

    private static byte[] NewPacket(int size, ushort type, ushort seq, uint myId, uint remoteId)
    {
        var p = new byte[size];
        BinaryPrimitives.WriteUInt32LittleEndian(p.AsSpan(OffLength), (uint)size);
        BinaryPrimitives.WriteUInt16LittleEndian(p.AsSpan(OffType), type);
        BinaryPrimitives.WriteUInt16LittleEndian(p.AsSpan(OffSeq), seq);
        BinaryPrimitives.WriteUInt32LittleEndian(p.AsSpan(OffSentId), myId);
        BinaryPrimitives.WriteUInt32LittleEndian(p.AsSpan(OffRcvdId), remoteId);
        return p;
    }

    /// Stamp a sequence number into an already-built packet (tracked sends).
    public static void SetSequence(byte[] packet, ushort seq) =>
        BinaryPrimitives.WriteUInt16LittleEndian(packet.AsSpan(OffSeq), seq);

    /// Session id for our end of a stream: the last two octets of the local IPv4
    /// address and the local UDP port (wfview icomudpbase.cpp and kappanhang
    /// streamcommon.go compute the same number). The radio only echoes it.
    public static uint MakeLocalId(ReadOnlySpan<byte> localIPv4, int localPort)
    {
        byte a = localIPv4.Length >= 4 ? localIPv4[2] : (byte)0;
        byte b = localIPv4.Length >= 4 ? localIPv4[3] : (byte)0;
        return (uint)(a << 24 | b << 16 | (localPort & 0xffff));
    }

    // ── Builders ───────────────────────────────────────────────────────────

    /// 16-byte control packet: are-you-there, are-you-ready, idle, disconnect,
    /// or a single-packet retransmit request (type 01 with the missing seq).
    public static byte[] BuildControl(ushort type, ushort seq, uint myId, uint remoteId) =>
        NewPacket(ControlSize, type, seq, myId, remoteId);

    /// Retransmit request for a list of (first, last) sequence ranges.
    public static byte[] BuildRetransmitRanges(IReadOnlyList<(ushort First, ushort Last)> ranges, uint myId, uint remoteId)
    {
        var p = NewPacket(ControlSize + ranges.Count * 4, TypeRetransmit, 0, myId, remoteId);
        for (int i = 0; i < ranges.Count; i++)
        {
            BinaryPrimitives.WriteUInt16LittleEndian(p.AsSpan(ControlSize + i * 4), ranges[i].First);
            BinaryPrimitives.WriteUInt16LittleEndian(p.AsSpan(ControlSize + i * 4 + 2), ranges[i].Last);
        }
        return p;
    }

    /// Parse the (first, last) ranges out of a variable-length retransmit request.
    public static List<(ushort First, ushort Last)> ParseRetransmitRanges(ReadOnlySpan<byte> p)
    {
        var list = new List<(ushort, ushort)>();
        for (int i = ControlSize; i + 4 <= p.Length; i += 4)
            list.Add((BinaryPrimitives.ReadUInt16LittleEndian(p[i..]),
                      BinaryPrimitives.ReadUInt16LittleEndian(p[(i + 2)..])));
        return list;
    }

    /// 21-byte ping. A request carries our clock (ms since midnight); a reply
    /// echoes the radio's sequence and time with reply = 01.
    public static byte[] BuildPing(ushort seq, uint myId, uint remoteId, byte reply, uint time)
    {
        var p = NewPacket(PingSize, TypePing, seq, myId, remoteId);
        p[OffPingReply] = reply;
        BinaryPrimitives.WriteUInt32LittleEndian(p.AsSpan(OffPingTime), time);
        return p;
    }

    public static bool IsPing(ReadOnlySpan<byte> p, out byte reply, out uint time)
    {
        reply = 0; time = 0;
        if (p.Length != PingSize || !TryReadHeader(p, out var h) || h.Type != TypePing) return false;
        reply = p[OffPingReply];
        time = BinaryPrimitives.ReadUInt32LittleEndian(p[OffPingTime..]);
        return true;
    }

    private static void WriteInner(byte[] p, byte requestType, ushort innerSeq, ushort tokRequest, uint token)
    {
        BinaryPrimitives.WriteUInt32BigEndian(p.AsSpan(OffPayloadSize), (uint)(p.Length - HeaderSize));
        p[OffRequestReply] = RequestFromClient;
        p[OffRequestType] = requestType;
        BinaryPrimitives.WriteUInt16BigEndian(p.AsSpan(OffInnerSeq), innerSeq);
        BinaryPrimitives.WriteUInt16LittleEndian(p.AsSpan(OffTokRequest), tokRequest);
        BinaryPrimitives.WriteUInt32LittleEndian(p.AsSpan(OffToken), token);
    }

    /// 0x80 login packet: encoded user name and password plus our computer name.
    public static byte[] BuildLogin(uint myId, uint remoteId, ushort innerSeq, ushort tokRequest,
        string user, string password, string computerName)
    {
        var p = NewPacket(LoginSize, TypeIdle, 0, myId, remoteId);
        WriteInner(p, 0x00, innerSeq, tokRequest, 0);
        IcomLanPasscode.Encode(user).CopyTo(p, OffLoginUser);
        IcomLanPasscode.Encode(password).CopyTo(p, OffLoginPassword);
        WriteAscii(p, OffLoginName, computerName, ComputerNameMaxLength);
        return p;
    }

    /// 0x40 token packet: confirm (02) after login, renew (05) every minute,
    /// remove (01) on disconnect.
    public static byte[] BuildToken(uint myId, uint remoteId, ushort innerSeq, ushort tokRequest, uint token, byte requestType)
    {
        var p = NewPacket(TokenSize, TypeIdle, 0, myId, remoteId);
        WriteInner(p, requestType, innerSeq, tokRequest, token);
        BinaryPrimitives.WriteUInt16BigEndian(p.AsSpan(OffResetCap), TokenResetCap);
        return p;
    }

    /// 0x90 stream request: asks the radio to open its CI-V and audio streams
    /// toward our two local UDP ports.
    public static byte[] BuildStreamRequest(uint myId, uint remoteId, ushort innerSeq, ushort tokRequest, uint token,
        RadioCapability radio, string user, StreamAudioRequest audio, int localCivPort, int localAudioPort)
    {
        var p = NewPacket(ConnInfoSize, TypeIdle, 0, myId, remoteId);
        WriteInner(p, StreamRequestType, innerSeq, tokRequest, token);
        if (radio.CommonCap == CommonCapUsesMac)
        {
            BinaryPrimitives.WriteUInt16LittleEndian(p.AsSpan(OffGuid + 7), CommonCapUsesMac);
            radio.Guid.AsSpan(0x0A, 6).CopyTo(p.AsSpan(OffGuid + 0x0A));
        }
        else
        {
            radio.Guid.CopyTo(p, OffGuid);
        }
        WriteAscii(p, OffConnName, radio.Name, 32);
        IcomLanPasscode.Encode(user).CopyTo(p, OffConnUser);
        p[OffConnRxEnable] = audio.RxEnable ? (byte)1 : (byte)0;
        p[OffConnTxEnable] = audio.TxEnable ? (byte)1 : (byte)0;
        p[OffConnRxCodec] = audio.RxCodec;
        p[OffConnTxCodec] = audio.TxEnable ? audio.TxCodec : (byte)0;
        BinaryPrimitives.WriteUInt32BigEndian(p.AsSpan(OffConnRxSample), (uint)audio.RxSampleRate);
        BinaryPrimitives.WriteUInt32BigEndian(p.AsSpan(OffConnTxSample), audio.TxEnable ? (uint)audio.TxSampleRate : 0);
        BinaryPrimitives.WriteUInt32BigEndian(p.AsSpan(OffConnCivPort), (uint)localCivPort);
        BinaryPrimitives.WriteUInt32BigEndian(p.AsSpan(OffConnAudioPort), (uint)localAudioPort);
        BinaryPrimitives.WriteUInt32BigEndian(p.AsSpan(OffConnTxBuffer), (uint)audio.TxBufferMs);
        p[OffConnConvert] = 1;
        return p;
    }

    /// CI-V data packet: 21-byte header (marker C1, length, big-endian CI-V
    /// sequence) followed by the raw CI-V frame(s).
    public static byte[] BuildCivData(uint myId, uint remoteId, ushort civSeq, ReadOnlySpan<byte> civ)
    {
        var p = NewPacket(CivHeaderSize + civ.Length, TypeIdle, 0, myId, remoteId);
        p[OffCivMarker] = CivDataMarker;
        BinaryPrimitives.WriteUInt16LittleEndian(p.AsSpan(OffCivLength), (ushort)civ.Length);
        BinaryPrimitives.WriteUInt16BigEndian(p.AsSpan(OffCivSendSeq), civSeq);
        civ.CopyTo(p.AsSpan(CivHeaderSize));
        return p;
    }

    /// 22-byte open/close request on the CI-V stream.
    public static byte[] BuildCivOpenClose(uint myId, uint remoteId, ushort civSeq, bool open)
    {
        var p = NewPacket(OpenCloseSize, TypeIdle, 0, myId, remoteId);
        BinaryPrimitives.WriteUInt16LittleEndian(p.AsSpan(OffCivMarker), OpenCloseData);
        BinaryPrimitives.WriteUInt16BigEndian(p.AsSpan(OffCivSendSeq), civSeq);
        p[OffOpenCloseMagic] = open ? CivOpenMagic : CivCloseMagic;
        return p;
    }

    // ── Parsers ────────────────────────────────────────────────────────────

    /// The CI-V bytes inside a data packet from the radio, or null if this
    /// packet is not CI-V data (idle, ping, retransmit request…).
    public static byte[]? TryGetCivPayload(ReadOnlySpan<byte> p)
    {
        if (p.Length <= CivHeaderSize || !TryReadHeader(p, out var h)) return null;
        if (h.Type == TypeRetransmit || h.Length != p.Length) return null;
        int len = BinaryPrimitives.ReadUInt16LittleEndian(p[OffCivLength..]);
        if (len + CivHeaderSize != p.Length) return null;
        return p[CivHeaderSize..].ToArray();
    }

    public readonly record struct LoginResponse(uint Error, ushort TokRequest, uint Token, string ConnectionType)
    {
        public bool BadCredentials => Error == ErrorBadCredentials;
    }

    // Audio data packet (community: wfview audio_packet in packettypes.h + icomudpaudio.cpp;
    // kappanhang audiostream.go — both agree). A 0x18-byte header (the usual 16 bytes,
    // then ident u16 @0x10, send-seq u16 @0x12, unused u16 @0x14, data length u16 BE @0x16),
    // then the samples from 0x18. wfview takes any packet of type != retransmit and at
    // least 0x20 bytes; kappanhang (48 kHz PCM) sees only 0x244 and 0x56C sizes.
    public const int AudioHeaderSize = 0x18;
    private const int AudioMinPacket = 0x20;

    // Transmit audio (community: wfview icomUdpAudio::receiveAudioData; kappanhang
    // audiostream.go sendPart1/sendPart2 — both agree): the same 0x18-byte header,
    // ident 0x0080 (bytes 80 00), send-seq big-endian @0x12, data length big-endian
    // @0x16, then at most 1364 bytes of samples per packet. A 20 ms frame at 48 kHz
    // (1920 bytes) goes as 1364 + 556, exactly kappanhang's two packet sizes.
    public const int TxAudioMaxBytes = 1364;
    private const ushort TxAudioIdent = 0x0080;
    private const int OffAudioIdent = 0x10;
    private const int OffAudioSendSeq = 0x12;
    private const int OffAudioDataLen = 0x16;

    /// One transmit-audio packet carrying little-endian 16-bit samples (codec 0x04).
    /// The header sequence number is stamped when the stream sends it.
    public static byte[] BuildTxAudio(uint myId, uint remoteId, ushort sendSeq, ReadOnlySpan<short> samples)
    {
        int bytes = samples.Length * 2;
        if (bytes == 0 || bytes > TxAudioMaxBytes)
            throw new ArgumentOutOfRangeException(nameof(samples), $"1 to {TxAudioMaxBytes / 2} samples per packet.");
        var p = NewPacket(AudioHeaderSize + bytes, TypeIdle, 0, myId, remoteId);
        BinaryPrimitives.WriteUInt16LittleEndian(p.AsSpan(OffAudioIdent), TxAudioIdent);
        BinaryPrimitives.WriteUInt16BigEndian(p.AsSpan(OffAudioSendSeq), sendSeq);
        BinaryPrimitives.WriteUInt16BigEndian(p.AsSpan(OffAudioDataLen), (ushort)bytes);
        for (int i = 0; i < samples.Length; i++)
            BinaryPrimitives.WriteInt16LittleEndian(p.AsSpan(AudioHeaderSize + i * 2), samples[i]);
        return p;
    }

    /// <summary>
    /// Reads the samples of one receive-audio packet sent with codec 0x04 (16-bit PCM,
    /// one channel). Both sources treat those samples as little-endian signed 16-bit
    /// (wfview toQAudioFormat: LittleEndian; kappanhang: pulse SAMPLE_S16LE). Returns
    /// false for anything that is not an audio data packet.
    /// </summary>
    public static bool TryParseAudioPcm16(ReadOnlySpan<byte> p, out short[] samples)
    {
        samples = Array.Empty<short>();
        if (p.Length < AudioMinPacket || !TryReadHeader(p, out var h)) return false;
        if (h.Type == TypeRetransmit) return false;
        var data = p[AudioHeaderSize..];
        int count = data.Length / 2;
        samples = new short[count];
        for (int i = 0; i < count; i++)
            samples[i] = BinaryPrimitives.ReadInt16LittleEndian(data.Slice(i * 2, 2));
        return true;
    }

    public static bool TryParseLoginResponse(ReadOnlySpan<byte> p, out LoginResponse r)
    {
        r = default;
        if (p.Length != LoginResponseSize || !TryReadHeader(p, out var h) || h.Type == TypeRetransmit) return false;
        r = new LoginResponse(
            BinaryPrimitives.ReadUInt32LittleEndian(p[OffError..]),
            BinaryPrimitives.ReadUInt16LittleEndian(p[OffTokRequest..]),
            BinaryPrimitives.ReadUInt32LittleEndian(p[OffToken..]),
            ReadAscii(p.Slice(OffLoginConnectionType, 16)));
        return true;
    }

    public readonly record struct TokenResponse(byte RequestType, uint Response)
    {
        public bool Ok => Response == 0;
    }

    public static bool TryParseTokenResponse(ReadOnlySpan<byte> p, out TokenResponse r)
    {
        r = default;
        if (p.Length != TokenSize || !TryReadHeader(p, out var h) || h.Type == TypeRetransmit) return false;
        if (p[OffRequestReply] != ReplyFromRadio) return false;
        r = new TokenResponse(p[OffRequestType], BinaryPrimitives.ReadUInt32LittleEndian(p[OffError..]));
        return true;
    }

    public readonly record struct StatusPacket(uint Error, bool Disconnected, int CivPort, int AudioPort)
    {
        public bool Refused => Error == ErrorRefused;
    }

    public static bool TryParseStatus(ReadOnlySpan<byte> p, out StatusPacket r)
    {
        r = default;
        if (p.Length != StatusSize || !TryReadHeader(p, out var h) || h.Type == TypeRetransmit) return false;
        r = new StatusPacket(
            BinaryPrimitives.ReadUInt32LittleEndian(p[OffError..]),
            p[OffStatusDisconnected] == 0x01,
            BinaryPrimitives.ReadUInt16BigEndian(p[OffStatusCivPort..]),
            BinaryPrimitives.ReadUInt16BigEndian(p[OffStatusAudioPort..]));
        return true;
    }

    /// One radio entry of the capabilities packet the radio sends after login.
    public sealed record RadioCapability(byte[] Guid, ushort CommonCap, string Name, string AudioName,
        byte CivAddress, ushort RxSampleRates, ushort TxSampleRates, uint BaudRate);

    public static bool TryParseCapabilities(ReadOnlySpan<byte> p, out List<RadioCapability> radios)
    {
        radios = new List<RadioCapability>();
        if (p.Length <= CapabilitiesHeaderSize) return false;
        if ((p.Length - CapabilitiesHeaderSize) % RadioCapabilitySize != 0) return false;
        if (!TryReadHeader(p, out var h) || h.Length != p.Length) return false;
        for (int off = CapabilitiesHeaderSize; off < p.Length; off += RadioCapabilitySize)
        {
            var r = p.Slice(off, RadioCapabilitySize);
            radios.Add(new RadioCapability(
                Guid: r[..16].ToArray(),
                CommonCap: BinaryPrimitives.ReadUInt16LittleEndian(r[0x07..]),
                Name: ReadAscii(r.Slice(0x10, 32)),
                AudioName: ReadAscii(r.Slice(0x30, 32)),
                CivAddress: r[0x52],
                RxSampleRates: BinaryPrimitives.ReadUInt16LittleEndian(r[0x53..]),
                TxSampleRates: BinaryPrimitives.ReadUInt16LittleEndian(r[0x55..]),
                BaudRate: BinaryPrimitives.ReadUInt32BigEndian(r[0x5A..])));
        }
        return radios.Count > 0;
    }

    /// The radio's "who is connected" report (same 0x90 size as our request).
    public readonly record struct ConnInfo(bool Busy, string Computer);

    public static bool TryParseConnInfo(ReadOnlySpan<byte> p, out ConnInfo r)
    {
        r = default;
        if (p.Length != ConnInfoSize || !TryReadHeader(p, out var h) || h.Type == TypeRetransmit) return false;
        r = new ConnInfo(BinaryPrimitives.ReadUInt32LittleEndian(p[OffConnBusy..]) != 0,
                         ReadAscii(p.Slice(OffConnComputer, 16)));
        return true;
    }

    // ── ASCII helpers ──────────────────────────────────────────────────────

    private static void WriteAscii(byte[] p, int offset, string text, int max)
    {
        var bytes = Encoding.ASCII.GetBytes(text);
        Array.Copy(bytes, 0, p, offset, Math.Min(bytes.Length, max));
    }

    private static string ReadAscii(ReadOnlySpan<byte> field)
    {
        int end = field.IndexOf((byte)0);
        if (end < 0) end = field.Length;
        return Encoding.ASCII.GetString(field[..end]);
    }
}

/// What audio the stream request asks the radio for: receive and transmit, both 16-bit
/// PCM at 48 kHz (codec 0x04) — what both community sources ask for (kappanhang sends
/// 01 01 04 04 and 48000 twice; wfview's default). TxBufferMs is the radio's transmit
/// buffer: wfview's default 150 ms (kappanhang uses 300 ms).
public sealed record StreamAudioRequest(
    bool RxEnable = true,
    bool TxEnable = true,
    byte RxCodec = IcomLanPackets.CodecPcm16Mono,
    byte TxCodec = IcomLanPackets.CodecPcm16Mono,
    int RxSampleRate = 48000,
    int TxSampleRate = 48000,
    int TxBufferMs = 150);

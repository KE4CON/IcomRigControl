using System.Buffers.Binary;
using IcomRigControl.CivEngine.IcomLan;
using Xunit;
using static IcomRigControl.CivEngine.IcomLan.IcomLanPackets;

namespace IcomRigControl.Tests;

/// <summary>
/// Icom network remote protocol (IC-7300MK2 LAN, IC-705 Wi-Fi), packet layer.
/// The radio-side vectors below are the captures printed in kappanhang's
/// controlstream.go comments (real IC-705 traffic; kappanhang is MIT, Copyright (c)
/// 2020 Norbert Varga HA2NON, Akos Marton ES1AKOS). Every layout they check
/// was also read from wfview's packettypes.h (GPLv3) — see IcomLanPackets.
/// </summary>
public class IcomLanPacketsTests
{
    private static readonly byte[] Ic705Capabilities =
    {
        0xa8, 0x00, 0x00, 0x00, 0x00, 0x00, 0x02, 0x00, 0x01, 0x13, 0x11, 0x18, 0x38, 0xff, 0x55, 0x7d,
        0x00, 0x00, 0x00, 0x98, 0x02, 0x02, 0x00, 0x07, 0x00, 0x00, 0x7f, 0x91, 0x00, 0x00, 0x4f, 0x0d,
        0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00,
        0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00,
        0x00, 0x01, 0x93, 0x8a, 0x01, 0x24, 0x17, 0x64, 0xbc, 0x4b, 0xa3, 0xa0, 0x13, 0x58, 0x41, 0x04,
        0x58, 0x2d, 0x49, 0x43, 0x2d, 0x37, 0x30, 0x35, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00,
        0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00,
        0x00, 0x00, 0x49, 0x43, 0x4f, 0x4d, 0x5f, 0x56, 0x41, 0x55, 0x44, 0x49, 0x4f, 0x00, 0x00, 0x00,
        0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00,
        0x00, 0x00, 0x3f, 0x3f, 0xa4, 0x01, 0xff, 0x01, 0xff, 0x01, 0x01, 0x01, 0x00, 0x00, 0x4b, 0x00,
        0x01, 0x50, 0x00, 0xb8, 0x0b, 0x00, 0x00, 0x00,
    };

    private static readonly byte[] Ic705StreamReply =
    {
        0x90, 0x00, 0x00, 0x00, 0x00, 0x00, 0x19, 0x00, 0xc6, 0x5f, 0x6f, 0x0c, 0x5f, 0x8b, 0x1e, 0x89,
        0x00, 0x00, 0x00, 0x80, 0x03, 0x00, 0x00, 0x00, 0x00, 0x00, 0x31, 0x30, 0x31, 0x47, 0x39, 0x07,
        0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x10, 0x80, 0x00, 0x00, 0x90, 0xc7, 0x0e, 0x86, 0x01,
        0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00,
        0x49, 0x43, 0x2d, 0x37, 0x30, 0x35, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00,
        0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00,
        0x01, 0x00, 0x00, 0x00, 0x69, 0x63, 0x6f, 0x6d, 0x2d, 0x70, 0x63, 0x00, 0x00, 0x00, 0x00, 0x00,
        0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00,
        0x00, 0x00, 0x00, 0x00, 0xc0, 0xa8, 0x03, 0x03, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00,
    };

    private static readonly byte[] Ic705StatusRefused =
    {
        0x50, 0x00, 0x00, 0x00, 0x00, 0x00, 0x03, 0x00, 0x86, 0x1f, 0x2f, 0xcc, 0x03, 0x03, 0x89, 0x29,
        0x00, 0x00, 0x00, 0x40, 0x02, 0x03, 0x00, 0x52, 0x00, 0x00, 0xf8, 0xad, 0x06, 0x8d, 0xda, 0x7b,
        0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x10, 0x80, 0x00, 0x00, 0x90, 0xc7, 0x0e, 0x86, 0x01,
        0xff, 0xff, 0xff, 0xff, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00,
        0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00,
    };

    private static readonly byte[] Ic705TokenReply =
    {
        0x40, 0x00, 0x00, 0x00, 0x00, 0x00, 0x10, 0x00, 0x33, 0x60, 0xd4, 0xe5, 0xf4, 0x67, 0x86, 0xe1,
        0x00, 0x00, 0x00, 0x30, 0x02, 0x05, 0x00, 0x02, 0x00, 0x00, 0x35, 0x34, 0x76, 0x11, 0xb9, 0xd0,
        0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00,
        0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00,
    };

    private static readonly byte[] Ic705LoginReply =
    {
        0x60, 0x00, 0x00, 0x00, 0x00, 0x00, 0x01, 0x00, 0xe6, 0xb2, 0x7b, 0x7b, 0xbb, 0x41, 0x3f, 0x2b,
        0x00, 0x00, 0x00, 0x50, 0x02, 0x00, 0x00, 0x00, 0x00, 0x00, 0x5d, 0x37, 0x12, 0x82, 0x3b, 0xde,
        0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00,
        0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00,
        0x46, 0x54, 0x54, 0x48, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00,
        0x01, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00,
    };

    private static readonly byte[] PcTokenRequest =
    {
        0x40, 0x00, 0x00, 0x00, 0x00, 0x00, 0x0d, 0x00, 0xbb, 0x41, 0x3f, 0x2b, 0xe6, 0xb2, 0x7b, 0x7b,
        0x00, 0x00, 0x00, 0x30, 0x01, 0x05, 0x00, 0x02, 0x00, 0x00, 0x5d, 0x37, 0x12, 0x82, 0x3b, 0xde,
        0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00,
        0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00,
    };

    // ── Passcode ──────────────────────────────────────────────────────────
    // Expected values computed from kappanhang's passcode.go table with a separate
    // script, which also confirmed wfview's table is identical for 32..126.
    [Theory]
    [InlineData("admin", "38406a244d0000000000000000000000")]
    [InlineData("password", "282b5c447a2236770000000000000000")]
    [InlineData("KE4CON", "4f2a7c2a484800000000000000000000")]
    [InlineData("~~~~~~~~~~~~~~~~", "52475d4c42662023464e57453d677660")] // exercises the wrap above 126
    public void Passcode_MatchesBothCommunitySources(string text, string expectedHex)
    {
        Assert.Equal(expectedHex, Convert.ToHexString(IcomLanPasscode.Encode(text)).ToLowerInvariant());
    }

    [Fact]
    public void Passcode_StopsAtSixteenCharacters()
    {
        var a = IcomLanPasscode.Encode("abcdefghijklmnop");
        var b = IcomLanPasscode.Encode("abcdefghijklmnopEXTRA");
        Assert.Equal(16, a.Length);
        Assert.Equal(a, b);
    }

    // ── Header and control packets ────────────────────────────────────────
    [Fact]
    public void Control_AreYouThere_HasTheSixteenByteLayout()
    {
        var p = BuildControl(TypeAreYouThere, 0, 0x2B3F41BB, 0);
        Assert.Equal(new byte[] { 0x10, 0, 0, 0, 0x03, 0, 0, 0, 0xbb, 0x41, 0x3f, 0x2b, 0, 0, 0, 0 }, p);
    }

    [Fact]
    public void Control_AreYouReady_UsesSequenceOne()
    {
        // kappanhang streamcommon.go sendPkt6: 10 00 00 00 06 00 01 00 …; wfview sendControl(false, 0x06, 0x01).
        var p = BuildControl(TypeAreYouReady, 1, 1, 2);
        Assert.Equal(new byte[] { 0x10, 0, 0, 0, 0x06, 0, 0x01, 0 }, p[..8]);
    }

    [Fact]
    public void LocalId_IsLastTwoAddressOctetsAndPort()
    {
        Assert.Equal(0x0305C351u, MakeLocalId(new byte[] { 192, 168, 3, 5 }, 50001));
    }

    [Fact]
    public void Header_ReadsBackWhatWasWritten()
    {
        var p = BuildControl(TypeIdle, 0x1234, 0xAABBCCDD, 0x11223344);
        Assert.True(TryReadHeader(p, out var h));
        Assert.Equal(new Header(16, TypeIdle, 0x1234, 0xAABBCCDD, 0x11223344), h);
    }

    [Fact]
    public void Ping_ReplyEchoesSequenceAndTime()
    {
        var p = BuildPing(0x0e1c, 1, 2, PingReply, 0x00122b57);
        Assert.Equal(PingSize, p.Length);
        Assert.True(IsPing(p, out var reply, out var time));
        Assert.Equal(PingReply, reply);
        Assert.Equal(0x00122b57u, time);
        // Same shape as kappanhang pkt7.go's captured reply: … 07 00 1c 0e … 01 57 2b 12 00
        Assert.Equal(new byte[] { 0x07, 0x00, 0x1c, 0x0e }, p[4..8]);
        Assert.Equal(new byte[] { 0x01, 0x57, 0x2b, 0x12, 0x00 }, p[16..21]);
    }

    [Fact]
    public void RetransmitRanges_RoundTrip()
    {
        var p = BuildRetransmitRanges(new[] { ((ushort)5, (ushort)7), ((ushort)0xfffe, (ushort)1) }, 1, 2);
        Assert.Equal(0x18, p.Length);
        Assert.Equal(new[] { ((ushort)5, (ushort)7), ((ushort)0xfffe, (ushort)1) }, ParseRetransmitRanges(p));
    }

    // ── Login / token / stream request ────────────────────────────────────
    [Fact]
    public void Token_MatchesTheCapturedPcRequest_ExceptWfviewsResetCap()
    {
        var p = BuildToken(myId: 0x2B3F41BB, remoteId: 0x7B7BB2E6, innerSeq: 2, tokRequest: 0x375d,
            token: 0xde3b8212, requestType: TokenRenew);
        SetSequence(p, 0x000d);
        var expected = (byte[])PcTokenRequest.Clone();
        // kappanhang leaves 0x24 zero; wfview writes 07 98 there. We follow wfview (see IcomLanPackets).
        expected[0x24] = 0x07;
        expected[0x25] = 0x98;
        Assert.Equal(expected, p);
    }

    [Fact]
    public void Login_PutsEachFieldAtItsOffset()
    {
        var p = BuildLogin(1, 2, innerSeq: 0, tokRequest: 0xBEEF, "admin", "password", "icom-pc");
        Assert.Equal(LoginSize, p.Length);
        Assert.Equal(new byte[] { 0x00, 0x00, 0x00, 0x70, 0x01, 0x00 }, p[0x10..0x16]); // payload size, request, type 00
        Assert.Equal(new byte[] { 0xEF, 0xBE }, p[0x1a..0x1c]);
        Assert.Equal(IcomLanPasscode.Encode("admin"), p[0x40..0x50]);
        Assert.Equal(IcomLanPasscode.Encode("password"), p[0x50..0x60]);
        Assert.Equal("icom-pc"u8.ToArray(), p[0x60..0x67]);
        Assert.Equal(0, p[0x67]);
    }

    [Fact]
    public void StreamRequest_MatchesKappanhangLayout()
    {
        Assert.True(TryParseCapabilities(Ic705Capabilities, out var radios));
        var audio = new StreamAudioRequest(RxEnable: true, TxEnable: true, RxSampleRate: 48000, TxSampleRate: 48000, TxBufferMs: 150);
        var p = BuildStreamRequest(1, 2, innerSeq: 3, tokRequest: 0x3435, token: 0xd0b91176,
            radios[0], "admin", audio, localCivPort: 50002, localAudioPort: 50003);

        Assert.Equal(ConnInfoSize, p.Length);
        Assert.Equal(new byte[] { 0x00, 0x00, 0x00, 0x80, 0x01, 0x03, 0x00, 0x03 }, p[0x10..0x18]);
        Assert.Equal(new byte[] { 0x35, 0x34, 0x76, 0x11, 0xb9, 0xd0 }, p[0x1a..0x20]);
        Assert.Equal(Ic705Capabilities[0x42..0x52], p[0x20..0x30]);        // the radio's 16-byte id
        Assert.Equal("IC-705"u8.ToArray(), p[0x40..0x46]);
        Assert.Equal(IcomLanPasscode.Encode("admin"), p[0x60..0x70]);
        // 01 01 04 04 | 00 00 bb 80 | 00 00 bb 80 | 00 00 c3 52 | 00 00 c3 53 | 00 00 00 96 | 01
        Assert.Equal(new byte[]
        {
            0x01, 0x01, 0x04, 0x04, 0x00, 0x00, 0xbb, 0x80, 0x00, 0x00, 0xbb, 0x80,
            0x00, 0x00, 0xc3, 0x52, 0x00, 0x00, 0xc3, 0x53, 0x00, 0x00, 0x00, 0x96, 0x01,
        }, p[0x70..0x89]);
    }

    [Fact]
    public void StreamRequest_ReceiveOnly_ZeroesTheTransmitFields()
    {
        Assert.True(TryParseCapabilities(Ic705Capabilities, out var radios));
        var p = BuildStreamRequest(1, 2, 0, 0, 0, radios[0], "u", new StreamAudioRequest(TxEnable: false), 1, 2);
        Assert.Equal(1, p[0x70]);
        Assert.Equal(0, p[0x71]);
        Assert.Equal(0, p[0x73]);
        Assert.Equal(0u, BinaryPrimitives.ReadUInt32BigEndian(p.AsSpan(0x78)));
    }

    [Fact]
    public void StreamRequest_Default_AsksForBothDirections_LikeKappanhang()
    {
        Assert.True(TryParseCapabilities(Ic705Capabilities, out var radios));
        var p = BuildStreamRequest(1, 2, 0, 0, 0, radios[0], "u", new StreamAudioRequest(), 1, 2);
        Assert.Equal(new byte[] { 0x01, 0x01, 0x04, 0x04 }, p[0x70..0x74]);
        Assert.Equal(48000u, BinaryPrimitives.ReadUInt32BigEndian(p.AsSpan(0x74)));
        Assert.Equal(48000u, BinaryPrimitives.ReadUInt32BigEndian(p.AsSpan(0x78)));
    }

    // ── Transmit audio ────────────────────────────────────────────────────
    // kappanhang audiostream.go sendPart1: 6c 05 00 00 00 00 00 00 <sentId> <rcvdId>
    // 80 00 <seq hi> <seq lo> 00 00 <len hi> <len lo> + 1364 bytes; sendPart2 the same with
    // 44 02 and 556 bytes. wfview receiveAudioData: ident 0x0080, sendseq and datalen
    // big-endian, chunks of at most 1364 bytes.
    [Theory]
    [InlineData(682, new byte[] { 0x6c, 0x05, 0x00, 0x00, 0x00, 0x00 })]
    [InlineData(278, new byte[] { 0x44, 0x02, 0x00, 0x00, 0x00, 0x00 })]
    public void TxAudio_MatchesKappanhangsTwoPacketShapes(int samples, byte[] start)
    {
        var pcm = Enumerable.Range(0, samples).Select(i => (short)(i * 11 - 3000)).ToArray();
        var p = BuildTxAudio(0x11223344, 0x55667788, sendSeq: 0x0102, pcm);

        Assert.Equal(start, p[..6]);
        Assert.Equal(new byte[] { 0x80, 0x00, 0x01, 0x02, 0x00, 0x00 }, p[0x10..0x16]);
        Assert.Equal(samples * 2, BinaryPrimitives.ReadUInt16BigEndian(p.AsSpan(0x16)));
        Assert.Equal(0x11223344u, BinaryPrimitives.ReadUInt32LittleEndian(p.AsSpan(0x08)));
        Assert.Equal(0x55667788u, BinaryPrimitives.ReadUInt32LittleEndian(p.AsSpan(0x0C)));
        // The samples read back through the receive parser unchanged (little-endian both ways).
        Assert.True(TryParseAudioPcm16(p, out var back));
        Assert.Equal(pcm, back);
    }

    [Fact]
    public void TxAudio_RefusesMoreThan1364BytesOrNothing()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => BuildTxAudio(1, 2, 0, new short[683]));
        Assert.Throws<ArgumentOutOfRangeException>(() => BuildTxAudio(1, 2, 0, Array.Empty<short>()));
    }

    // ── CI-V stream ───────────────────────────────────────────────────────
    [Fact]
    public void CivData_HeaderMatchesBothSources()
    {
        var civ = new byte[] { 0xFE, 0xFE, 0xB6, 0xE0, 0x03, 0xFD };
        var p = BuildCivData(0x01020304, 0x05060708, civSeq: 0x0102, civ);
        Assert.Equal(new byte[]
        {
            0x1b, 0, 0, 0, 0, 0, 0, 0, 0x04, 0x03, 0x02, 0x01, 0x08, 0x07, 0x06, 0x05,
            0xC1, 0x06, 0x00, 0x01, 0x02,   // marker, length (LE), CI-V sequence (BE)
            0xFE, 0xFE, 0xB6, 0xE0, 0x03, 0xFD,
        }, p);
        Assert.Equal(civ, TryGetCivPayload(p));
    }

    [Fact]
    public void CivPayload_RejectsALengthMismatch()
    {
        var p = BuildCivData(1, 2, 0, new byte[] { 0xFE, 0xFE, 0x94, 0xE0, 0x03, 0xFD });
        p[0x11] = 0x05; // claims 5 bytes, carries 6
        Assert.Null(TryGetCivPayload(p));
        Assert.Null(TryGetCivPayload(BuildControl(TypeIdle, 1, 1, 2)));
    }

    [Fact]
    public void CivOpenClose_LayoutAndMagic()
    {
        var open = BuildCivOpenClose(1, 2, civSeq: 0x0001, open: true);
        Assert.Equal(OpenCloseSize, open.Length);
        Assert.Equal(new byte[] { 0xC0, 0x01, 0x00, 0x00, 0x01, CivOpenMagic }, open[0x10..0x16]);
        Assert.Equal(CivCloseMagic, BuildCivOpenClose(1, 2, 2, open: false)[0x15]);
    }

    // ── Radio replies (captured IC-705 traffic) ───────────────────────────
    [Fact]
    public void LoginReply_Parses()
    {
        Assert.True(TryParseLoginResponse(Ic705LoginReply, out var r));
        Assert.False(r.BadCredentials);
        Assert.Equal(0x375d, r.TokRequest);
        Assert.Equal(0xde3b8212u, r.Token);
        Assert.Equal("FTTH", r.ConnectionType);
    }

    [Fact]
    public void LoginReply_BadPassword_IsRecognized()
    {
        var p = (byte[])Ic705LoginReply.Clone();
        p[0x30] = 0xff; p[0x31] = 0xff; p[0x32] = 0xff; p[0x33] = 0xfe; // kappanhang: r[48:52] == ff ff ff fe
        Assert.True(TryParseLoginResponse(p, out var r));
        Assert.True(r.BadCredentials);
    }

    [Fact]
    public void TokenReply_Parses()
    {
        Assert.True(TryParseTokenResponse(Ic705TokenReply, out var r));
        Assert.Equal(TokenRenew, r.RequestType);
        Assert.True(r.Ok);
        Assert.False(TryParseTokenResponse(PcTokenRequest, out _)); // our own request is not a reply
    }

    [Fact]
    public void Capabilities_Ic705_ReportsNameAudioAndCivAddress()
    {
        Assert.True(TryParseCapabilities(Ic705Capabilities, out var radios));
        var r = Assert.Single(radios);
        Assert.Equal("IC-705", r.Name);
        Assert.Equal("ICOM_VAUDIO", r.AudioName);
        Assert.Equal(0xA4, r.CivAddress);   // the IC-705's CI-V address
        Assert.NotEqual(CommonCapUsesMac, r.CommonCap);
    }

    [Fact]
    public void Status_Refused_IsRecognized()
    {
        Assert.True(TryParseStatus(Ic705StatusRefused, out var s));
        Assert.True(s.Refused);
    }

    [Fact]
    public void Status_Success_ReadsBigEndianPorts()
    {
        var p = BuildControl(TypeIdle, 0, 1, 2);
        Array.Resize(ref p, StatusSize);
        BinaryPrimitives.WriteUInt32LittleEndian(p, StatusSize);
        p[0x42] = 0xC3; p[0x43] = 0x52; // 50002
        p[0x46] = 0xC3; p[0x47] = 0x53; // 50003
        Assert.True(TryParseStatus(p, out var s));
        Assert.False(s.Refused);
        Assert.False(s.Disconnected);
        Assert.Equal(50002, s.CivPort);
        Assert.Equal(50003, s.AudioPort);
    }

    [Fact]
    public void ConnInfoReply_ReportsBusyAndComputer()
    {
        Assert.True(TryParseConnInfo(Ic705StreamReply, out var c));
        Assert.True(c.Busy);
        Assert.Equal("icom-pc", c.Computer);
    }

    // ---- Receive audio (codec 0x04, 16-bit PCM mono) ----
    // kappanhang's audiostream.go handleRead accepts exactly these two packet starts:
    // 6c 05 00 00 00 00 (0x56C = 1388 bytes) and 44 02 00 00 00 00 (0x244 = 580 bytes),
    // and takes the samples from byte 24 (0x18) — the same offset wfview's
    // icomudpaudio.cpp uses (r.mid(0x18)).
    private static byte[] AudioPacket(int totalLength, ushort seq, Func<int, short> sample)
    {
        var p = new byte[totalLength];
        BinaryPrimitives.WriteUInt32LittleEndian(p, (uint)totalLength);
        BinaryPrimitives.WriteUInt16LittleEndian(p.AsSpan(6), seq);
        p[0x10] = 0x80; // ident, as kappanhang sends it
        BinaryPrimitives.WriteUInt16BigEndian(p.AsSpan(0x16), (ushort)(totalLength - 0x18));
        for (int i = 0; i < (totalLength - 0x18) / 2; i++)
            BinaryPrimitives.WriteInt16LittleEndian(p.AsSpan(0x18 + i * 2), sample(i));
        return p;
    }

    [Theory]
    [InlineData(0x244, new byte[] { 0x44, 0x02, 0x00, 0x00, 0x00, 0x00 })]
    [InlineData(0x56C, new byte[] { 0x6C, 0x05, 0x00, 0x00, 0x00, 0x00 })]
    public void Audio_KappanhangPacketSizes_ParseToLittleEndianSamples(int length, byte[] start)
    {
        var p = AudioPacket(length, 9, i => (short)(i * 37 - 5000));
        Assert.Equal(start, p[..6]);

        Assert.True(TryParseAudioPcm16(p, out var samples));
        Assert.Equal((length - 0x18) / 2, samples.Length);
        Assert.Equal(-5000, samples[0]);
        Assert.Equal((short)(5 * 37 - 5000), samples[5]);
    }

    [Fact]
    public void Audio_ByteOrder_IsLittleEndian()
    {
        var p = AudioPacket(0x20, 1, _ => 0);
        p[0x18] = 0x34; p[0x19] = 0x12; // 0x1234 little-endian
        p[0x1A] = 0xFF; p[0x1B] = 0x7F; // 32767
        p[0x1C] = 0x00; p[0x1D] = 0x80; // -32768
        Assert.True(TryParseAudioPcm16(p, out var s));
        Assert.Equal(new short[] { 0x1234, short.MaxValue, short.MinValue, 0 }, s);
    }

    [Fact]
    public void Audio_RejectsControlPingAndRetransmitPackets()
    {
        Assert.False(TryParseAudioPcm16(BuildControl(TypeIdle, 3, 1, 2), out _));      // 16 bytes
        Assert.False(TryParseAudioPcm16(AudioPacket(0x1F, 1, _ => 0)[..0x1F], out _)); // under wfview's 0x20
        var resend = AudioPacket(0x40, 1, _ => 0);
        BinaryPrimitives.WriteUInt16LittleEndian(resend.AsSpan(4), TypeRetransmit);
        Assert.False(TryParseAudioPcm16(resend, out _));
    }
}

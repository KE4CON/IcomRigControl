using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.Text;
using IcomRigControl.Services;
using Xunit;

namespace IcomRigControl.Tests;

/// <summary>
/// Verifies the WSJT-X UDP parser against packets built byte-for-byte to the
/// documented NetworkMessage.hpp wire layout (big endian; magic 0xADBCCBDA;
/// utf8 = uint32 length + bytes, 0xFFFFFFFF = null; QTime = uint32 ms; bool = 1
/// byte; delta-time = double; fields appended across schema versions). Building
/// the bytes from the spec and reading them back is the independent check that
/// the layout was implemented, not assumed.
/// </summary>
public class WsjtxProtocolTests
{
    /// Writes a WSJT-X datagram in the documented big-endian QDataStream form.
    private sealed class Packet
    {
        private readonly List<byte> _b = new();

        public static Packet Message(WsjtxProtocol.MessageType type, string id)
        {
            var p = new Packet();
            p.U32(WsjtxProtocol.Magic);
            p.U32(3); // schema 3 (Qt_5_4)
            p.U32((uint)type);
            p.Utf8(id);
            return p;
        }

        public Packet U32(uint v) { Span4(v); return this; }
        private void Span4(uint v) { var s = new byte[4]; BinaryPrimitives.WriteUInt32BigEndian(s, v); _b.AddRange(s); }
        public Packet I32(int v) { var s = new byte[4]; BinaryPrimitives.WriteInt32BigEndian(s, v); _b.AddRange(s); return this; }
        public Packet U64(ulong v) { var s = new byte[8]; BinaryPrimitives.WriteUInt64BigEndian(s, v); _b.AddRange(s); return this; }
        public Packet Dbl(double v) { var s = new byte[8]; BinaryPrimitives.WriteDoubleBigEndian(s, v); _b.AddRange(s); return this; }
        public Packet Bool(bool v) { _b.Add((byte)(v ? 1 : 0)); return this; }
        public Packet QTime(TimeSpan t) => U32((uint)t.TotalMilliseconds);
        public Packet Utf8(string? s)
        {
            if (s is null) return U32(0xFFFFFFFF);
            var bytes = Encoding.UTF8.GetBytes(s);
            U32((uint)bytes.Length);
            _b.AddRange(bytes);
            return this;
        }
        public byte[] ToArray() => _b.ToArray();
    }

    [Fact]
    public void Parse_Decode_ReadsEveryField()
    {
        var time = new TimeSpan(0, 12, 34, 56, 0); // 12:34:56
        var bytes = Packet.Message(WsjtxProtocol.MessageType.Decode, "WSJT-X")
            .Bool(true)          // new
            .QTime(time)         // time
            .I32(-11)            // snr
            .Dbl(0.2)            // delta time (s)
            .U32(1500)           // delta frequency (Hz)
            .Utf8("~")           // mode (FT8)
            .Utf8("CQ K1ABC FN42") // message
            .Bool(false)         // low confidence
            .Bool(false)         // off air
            .ToArray();

        var msg = WsjtxProtocol.Parse(bytes);
        var d = Assert.IsType<WsjtxDecode>(msg);
        Assert.Equal("WSJT-X", d.Id);
        Assert.True(d.New);
        Assert.Equal(time, d.Time);
        Assert.Equal(-11, d.Snr);
        Assert.Equal(0.2, d.DeltaTime, 6);
        Assert.Equal(1500u, d.DeltaFrequencyHz);
        Assert.Equal("~", d.Mode);
        Assert.Equal("CQ K1ABC FN42", d.Message);
        Assert.False(d.LowConfidence);
        Assert.False(d.OffAir);
    }

    [Fact]
    public void Parse_Status_ReadsLeadingFields()
    {
        var bytes = Packet.Message(WsjtxProtocol.MessageType.Status, "WSJT-X")
            .U64(14_074_000)     // dial frequency Hz
            .Utf8("FT8")         // mode
            .Utf8("")            // dx call
            .Utf8("")            // report
            .Utf8("FT8")         // tx mode
            .Bool(false)         // tx enabled
            .Bool(false)         // transmitting
            .Bool(true)          // decoding
            .U32(1500)           // rx df
            .U32(1500)           // tx df
            .Utf8("K1ABC")       // de call
            .Utf8("FN42")        // de grid
            .Utf8("")            // dx grid
            .Bool(false)         // tx watchdog
            .Utf8("")            // sub mode
            .Bool(false)         // fast mode
            .ToArray();          // (special-op onward omitted — must still parse)

        var msg = WsjtxProtocol.Parse(bytes);
        var s = Assert.IsType<WsjtxStatus>(msg);
        Assert.Equal(14_074_000ul, s.DialFrequencyHz);
        Assert.Equal("FT8", s.Mode);
        Assert.True(s.Decoding);
        Assert.False(s.Transmitting);
        Assert.Equal(1500u, s.RxDf);
        Assert.Equal("K1ABC", s.DeCall);
        Assert.Equal("FN42", s.DeGrid);
    }

    [Fact]
    public void Parse_Status_TruncatedAfterDecoding_StillReadsWhatIsPresent()
    {
        // A schema-2 WSJT-X that stops after dxGrid (the schema-2 boundary): the
        // schema-3 appended fields (txWatchdog onward) are absent and must default.
        var bytes = Packet.Message(WsjtxProtocol.MessageType.Status, "X")
            .U64(7_074_000)
            .Utf8("FT8")
            .Utf8("").Utf8("").Utf8("FT8")
            .Bool(false).Bool(false).Bool(true)
            .U32(1500).U32(1500)         // rx df, tx df
            .Utf8("W9XYZ").Utf8("EN37").Utf8("") // de call, de grid, dx grid
            .ToArray();                  // (txWatchdog onward omitted)

        var s = Assert.IsType<WsjtxStatus>(WsjtxProtocol.Parse(bytes));
        Assert.Equal(7_074_000ul, s.DialFrequencyHz);
        Assert.Equal("FT8", s.Mode);
        Assert.True(s.Decoding);
        Assert.Equal("W9XYZ", s.DeCall);
        Assert.False(s.TxWatchdog); // appended schema-3 field absent -> default
        Assert.Equal("", s.ConfigurationName);
    }

    [Fact]
    public void Parse_Heartbeat_ReadsVersionFields()
    {
        var bytes = Packet.Message(WsjtxProtocol.MessageType.Heartbeat, "WSJT-X")
            .U32(3).Utf8("2.6.1").Utf8("abc123").ToArray();
        var h = Assert.IsType<WsjtxHeartbeat>(WsjtxProtocol.Parse(bytes));
        Assert.Equal(3u, h.MaxSchema);
        Assert.Equal("2.6.1", h.Version);
    }

    [Fact]
    public void Parse_NullQByteArray_BecomesEmptyString()
    {
        var bytes = Packet.Message(WsjtxProtocol.MessageType.Status, "X")
            .U64(0).Utf8(null) // mode sent as a null QByteArray (0xFFFFFFFF)
            .Utf8("").Utf8("").Utf8("")
            .Bool(false).Bool(false).Bool(false)
            .U32(0).U32(0)               // rx df, tx df
            .Utf8("").Utf8("").Utf8("")  // de call, de grid, dx grid (schema-2 boundary)
            .ToArray();
        var s = Assert.IsType<WsjtxStatus>(WsjtxProtocol.Parse(bytes));
        Assert.Equal("", s.Mode);
    }

    [Fact]
    public void Parse_WrongMagic_ReturnsNull()
    {
        var bytes = new Packet().U32(0x12345678).U32(3).U32(2).Utf8("x").ToArray();
        Assert.Null(WsjtxProtocol.Parse(bytes));
    }

    [Fact]
    public void Parse_UnmodeledType_ReturnsNull()
    {
        // QSO Logged (5) is not modeled by the monitor -> ignored.
        var bytes = Packet.Message(WsjtxProtocol.MessageType.QsoLogged, "X").ToArray();
        Assert.Null(WsjtxProtocol.Parse(bytes));
    }

    [Fact]
    public void Parse_Close_ReadsId()
    {
        var bytes = Packet.Message(WsjtxProtocol.MessageType.Close, "WSJT-X").ToArray();
        var c = Assert.IsType<WsjtxClose>(WsjtxProtocol.Parse(bytes));
        Assert.Equal("WSJT-X", c.Id);
    }

    [Fact]
    public void Parse_Garbage_ReturnsNullNotThrow()
    {
        Assert.Null(WsjtxProtocol.Parse(new byte[] { 1, 2, 3 }));
        Assert.Null(WsjtxProtocol.Parse(Array.Empty<byte>()));
    }
}

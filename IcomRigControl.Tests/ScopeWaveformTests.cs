using System;
using System.Collections.Generic;
using System.Linq;
using IcomRigControl.CivEngine;
using Xunit;

namespace IcomRigControl.Tests;

public class ScopeWaveformTests
{
    private static byte[] CenterHeader(long centerHz, long halfSpanHz, params byte[] points)
    {
        var b = new List<byte> { 0x00, 0x01, 0x01, 0x00 }; // ① VFO ② div01 ③ LAN ④ Center
        b.AddRange(BcdCodec.EncodeFrequency(centerHz));     // ⑤ centre (5B)
        b.AddRange(BcdCodec.EncodeFrequency(halfSpanHz));   // ⑤ span (5B, ± half-span)
        b.Add(0x00);                                        // ⑥ in range
        b.AddRange(points);                                 // ⑦ points
        return b.ToArray();
    }

    private static byte[] FixedHeader(long lowerHz, long higherHz, params byte[] points)
    {
        var b = new List<byte> { 0x00, 0x01, 0x01, 0x01 }; // ④ Fixed
        b.AddRange(BcdCodec.EncodeFrequency(lowerHz));
        b.AddRange(BcdCodec.EncodeFrequency(higherHz));
        b.Add(0x00);
        b.AddRange(points);
        return b.ToArray();
    }

    [Fact]
    public void Parse_CenterHeader_ReturnsCentreSpanAndPoints()
    {
        // 14.074 MHz centre, ±25 kHz half-span (50 kHz full width).
        var payload = CenterHeader(14_074_000, 25_000, 0x10, 0x20, 0x30);
        var points = ScopeWaveform.Parse(payload, out var geo);

        Assert.NotNull(geo);
        Assert.Equal(ScopeDisplayMode.Center, geo!.Mode);
        Assert.Equal(14_074_000, geo.CenterHz);
        Assert.Equal(50_000, geo.SpanHz);
        Assert.Equal(14_049_000, geo.LowerEdgeHz);
        Assert.Equal(14_099_000, geo.HigherEdgeHz);
        Assert.Equal(new[] { 0x10, 0x20, 0x30 }, points);
    }

    [Fact]
    public void Parse_FixedHeader_ReturnsEdgesCentreAndSpan()
    {
        var payload = FixedHeader(14_000_000, 14_100_000, 0x05, 0x06);
        var points = ScopeWaveform.Parse(payload, out var geo);

        Assert.NotNull(geo);
        Assert.Equal(ScopeDisplayMode.Fixed, geo!.Mode);
        Assert.Equal(14_000_000, geo.LowerEdgeHz);
        Assert.Equal(14_100_000, geo.HigherEdgeHz);
        Assert.Equal(100_000, geo.SpanHz);
        Assert.Equal(14_050_000, geo.CenterHz);
        Assert.Equal(new[] { 0x05, 0x06 }, points);
    }

    [Fact]
    public void Parse_UsbDivisionOneHeader_HasGeometryButNoPoints()
    {
        // Max division 11 (USB) division-01 frame is header-only (15 bytes).
        var b = new List<byte> { 0x00, 0x01, 0x11, 0x00 };
        b.AddRange(BcdCodec.EncodeFrequency(14_074_000));
        b.AddRange(BcdCodec.EncodeFrequency(25_000));
        b.Add(0x00);
        var points = ScopeWaveform.Parse(b.ToArray(), out var geo);

        Assert.NotNull(geo);
        Assert.Equal(14_074_000, geo!.CenterHz);
        Assert.Empty(points);
    }

    [Fact]
    public void Parse_LaterUsbDivision_StripsThreeByteHeaderReturnsPoints()
    {
        // Division 02 of 11: ① VFO ② current=02 ③ max=11, then points.
        var payload = new byte[] { 0x00, 0x02, 0x11, 0x41, 0x42, 0x43 };
        var points = ScopeWaveform.Parse(payload, out var geo);

        Assert.Null(geo);
        Assert.Equal(new[] { 0x41, 0x42, 0x43 }, points);
    }

    [Fact]
    public void Parse_LegacyRawFrame_AllBytesArePointsNoGeometry()
    {
        // A bare raw buffer (no structured header, e.g. a test/demo vector where the
        // leading bytes are real signal levels) is treated as pure data points.
        var payload = new byte[] { 0x10, 0x20, 0x30 };
        var points = ScopeWaveform.Parse(payload, out var geo);

        Assert.Null(geo);
        Assert.Equal(new[] { 0x10, 0x20, 0x30 }, points);
    }

    [Fact]
    public void Parse_NegativeLowerEdge_DecodedAsNegative()
    {
        // Lower edge flagged negative by 0xF in the 1 GHz nibble; higher edge +100 kHz.
        var lower = new byte[] { 0x00, 0x00, 0x10, 0x00, 0xF0 }; // -100 kHz
        var higher = BcdCodec.EncodeFrequency(100_000);
        var b = new List<byte> { 0x00, 0x01, 0x01, 0x01 };
        b.AddRange(lower);
        b.AddRange(higher);
        b.Add(0x00);
        _ = ScopeWaveform.Parse(b.ToArray(), out var geo);

        Assert.NotNull(geo);
        Assert.Equal(-100_000, geo!.LowerEdgeHz);
        Assert.Equal(100_000, geo.HigherEdgeHz);
        Assert.Equal(200_000, geo.SpanHz);
        Assert.Equal(0, geo.CenterHz);
    }
}

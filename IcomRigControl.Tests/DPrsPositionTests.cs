using System;
using System.Text;
using IcomRigControl.CivEngine;
using IcomRigControl.RigModel;
using Xunit;

namespace IcomRigControl.Tests;

/// <summary>
/// GPS / D-PRS position decoding (commands 23 00 and 20 03). The packed-BCD byte
/// layouts are grounded nibble-by-nibble on the IC-705 CI-V Reference "Manually
/// entered position data" / "MY position data" / "GPS/D-PRS data" blocks (pp. 23-25).
/// The lat/lon vectors below were derived from the manual's nibble order and
/// round-tripped against known coordinates as an independent second check. No hardware.
/// </summary>
public class DPrsPositionCodecTests
{
    // N 40°26.767'  →  40 + 26.767/60 = 40.446116...°
    // bytes: [deg10 deg1][min10 min1][.1 .01][.001 0][0 sign(N=1)]
    private static readonly byte[] LatN40 = { 0x40, 0x26, 0x76, 0x70, 0x01 };

    // W 087°39.000' →  -(87 + 39/60) = -87.65°
    // bytes: [0 deg100][deg10 deg1][min10 min1][.1 .01][.001 0][0 sign(W=0)]
    private static readonly byte[] LonW087 = { 0x00, 0x87, 0x39, 0x00, 0x00, 0x00 };

    [Fact]
    public void DecodeLatitude_NorthIsPositive_AndMinutesPack()
    {
        double? lat = DPrsPositionCodec.DecodeLatitude(LatN40);
        Assert.NotNull(lat);
        Assert.Equal(40.446116, lat!.Value, 5);
    }

    [Fact]
    public void DecodeLatitude_SouthIsNegative()
    {
        // same magnitude but sign nibble 0 = South
        byte[] south = { 0x40, 0x26, 0x76, 0x70, 0x00 };
        double? lat = DPrsPositionCodec.DecodeLatitude(south);
        Assert.Equal(-40.446116, lat!.Value, 5);
    }

    [Fact]
    public void DecodeLongitude_WestIsNegative_WithHundredsDigit()
    {
        double? lon = DPrsPositionCodec.DecodeLongitude(LonW087);
        Assert.NotNull(lon);
        Assert.Equal(-87.65, lon!.Value, 5);
    }

    [Fact]
    public void DecodeLongitude_EastIsPositive_Over100Degrees()
    {
        // E 139°45.000'  →  +(139 + 45/60) = 139.75°  (100-degree digit = 1, sign E=1)
        byte[] eastTokyo = { 0x01, 0x39, 0x45, 0x00, 0x00, 0x01 };
        double? lon = DPrsPositionCodec.DecodeLongitude(eastTokyo);
        Assert.Equal(139.75, lon!.Value, 5);
    }

    [Fact]
    public void DecodeAltitude_PositiveAndNegative()
    {
        // 123.4 m: [m10000 m1000][m100 m10][m1 .1][0 sign]
        byte[] up = { 0x00, 0x12, 0x34, 0x00 };
        Assert.Equal(123.4, DPrsPositionCodec.DecodeAltitudeMeters(up)!.Value, 3);
        byte[] down = { 0x00, 0x12, 0x34, 0x01 };     // sign nibble 1 = below sea level
        Assert.Equal(-123.4, DPrsPositionCodec.DecodeAltitudeMeters(down)!.Value, 3);
    }

    [Fact]
    public void DecodeCourseAndSpeed_AreBcd()
    {
        Assert.Equal(123, DPrsPositionCodec.DecodeCourseDegrees(new byte[] { 0x01, 0x23 }));
        // 42.5 km/h → 000425 BCD / 10
        Assert.Equal(42.5, DPrsPositionCodec.DecodeSpeedKmh(new byte[] { 0x00, 0x04, 0x25 })!.Value, 3);
    }

    [Fact]
    public void DecodeDateUtc_ParsesBcdTimestamp()
    {
        byte[] date = { 0x20, 0x26, 0x12, 0x05, 0x14, 0x30, 0x59 }; // 2026-12-05 14:30:59
        DateTime? when = DPrsPositionCodec.DecodeDateUtc(date);
        Assert.Equal(new DateTime(2026, 12, 5, 14, 30, 59, DateTimeKind.Utc), when);
    }

    [Fact]
    public void AllFfFields_DecodeToNull_NeverThrow()
    {
        Assert.Null(DPrsPositionCodec.DecodeLatitude(new byte[] { 0xFF, 0xFF, 0xFF, 0xFF, 0xFF }));
        Assert.Null(DPrsPositionCodec.DecodeAltitudeMeters(new byte[] { 0xFF, 0xFF, 0xFF, 0xFF }));
        Assert.Null(DPrsPositionCodec.DecodeCourseDegrees(new byte[] { 0xFF, 0xFF }));
        Assert.Null(DPrsPositionCodec.DecodeDateUtc(new byte[] { 0xFF, 0xFF, 0xFF, 0xFF, 0xFF, 0xFF, 0xFF }));
    }

    [Fact]
    public void DecodeMyPosition_FullFrame_ReadsFix()
    {
        // lat(5) lon(6) alt(4) course(2) speed(3) date(7)
        var data = Concat(
            LatN40, LonW087,
            new byte[] { 0x00, 0x01, 0x23, 0x00 },           // 12.3 m
            new byte[] { 0x00, 0x90 },                       // course 090
            new byte[] { 0x00, 0x00, 0x00 },                 // speed 0
            new byte[] { 0x20, 0x26, 0x12, 0x05, 0x00, 0x00, 0x00 });
        MyPosition pos = DPrsPositionCodec.DecodeMyPosition(data);
        Assert.True(pos.HasFix);
        Assert.Equal(40.446116, pos.Latitude!.Value, 5);
        Assert.Equal(-87.65, pos.Longitude!.Value, 5);
        Assert.Equal(90, pos.CourseDegrees);
    }

    [Fact]
    public void DecodeDPrsStation_ReadsCallsignSymbolAndPosition()
    {
        // callsign(9) symbol(2) lat(5) lon(6)
        var record = Concat(
            Encoding.ASCII.GetBytes("KE4CON-9 "),   // 9 chars
            Encoding.ASCII.GetBytes("/>"),          // symbol: car
            LatN40, LonW087);
        DPrsStation st = DPrsPositionCodec.DecodeDPrsStation(record);
        Assert.True(st.HasData);
        Assert.Equal("KE4CON-9", st.Callsign);
        Assert.Equal("/>", st.Symbol);
        Assert.Equal(40.446116, st.Latitude!.Value, 5);
        Assert.Equal(-87.65, st.Longitude!.Value, 5);
    }

    [Fact]
    public void DecodeDPrsStation_ShortRecord_IsNoData()
    {
        DPrsStation st = DPrsPositionCodec.DecodeDPrsStation(new byte[] { 0x41, 0x42 });
        Assert.False(st.HasData);
    }

    private static byte[] Concat(params byte[][] parts)
    {
        int n = 0;
        foreach (var p in parts) n += p.Length;
        var r = new byte[n];
        int i = 0;
        foreach (var p in parts) { Array.Copy(p, 0, r, i, p.Length); i += p.Length; }
        return r;
    }
}

public class DPrsFrameBuilderTests
{
    private readonly CivFrameBuilder _b = new(CivCommands.Addr705);

    [Fact]
    public void ReadMyPosition_BuildsCommand23_00()
    {
        byte[] f = _b.ReadMyPosition();
        // FE FE A4 E0 23 00 FD
        Assert.Equal(new byte[] { 0xFE, 0xFE, 0xA4, 0xE0, 0x23, 0x00, 0xFD }, f);
    }

    [Fact]
    public void ReadDvRxPosition_BuildsCommand20_03_01_00()
    {
        byte[] f = _b.ReadDvRxPosition();
        // FE FE A4 E0 20 03 01 00 FD
        Assert.Equal(new byte[] { 0xFE, 0xFE, 0xA4, 0xE0, 0x20, 0x03, 0x01, 0x00, 0xFD }, f);
    }

    [Fact]
    public void SetGpsTxMode_BuildsCommand1A05_0287()
    {
        byte[] f = _b.SetGpsTxMode(CivCommands.GpsTxDPrs);
        // FE FE A4 E0 1A 05 02 87 01 FD
        Assert.Equal(new byte[] { 0xFE, 0xFE, 0xA4, 0xE0, 0x1A, 0x05, 0x02, 0x87, 0x01, 0xFD }, f);
    }

    [Fact]
    public void SetGpsSelect_BuildsCommand1A05_0281()
    {
        byte[] f = _b.SetGpsSelect(CivCommands.GpsSelectManual);
        Assert.Equal(new byte[] { 0xFE, 0xFE, 0xA4, 0xE0, 0x1A, 0x05, 0x02, 0x81, 0x02, 0xFD }, f);
    }

    [Fact]
    public void SetManualPosition_BuildsCommand1A05_0286_WithPackedPosition()
    {
        byte[] f = _b.SetManualPosition(40.446116, -87.65, null);
        // header + 1A 05 02 86 + 15-byte payload + FD
        Assert.Equal(CivCommands.MemorySetMenu, f[4]);
        Assert.Equal(CivCommands.GpsSetSub, f[5]);
        Assert.Equal(CivCommands.GpsItemHi, f[6]);
        Assert.Equal(CivCommands.GpsManualPosLo, f[7]);
        // lat/lon match the verified vectors; altitude FF (null)
        Assert.Equal(new byte[] { 0x40, 0x26, 0x76, 0x70, 0x01 }, f[8..13]);
        Assert.Equal(new byte[] { 0x00, 0x87, 0x39, 0x00, 0x00, 0x00 }, f[13..19]);
        Assert.Equal(new byte[] { 0xFF, 0xFF, 0xFF, 0xFF }, f[19..23]);
        Assert.Equal(CivCommands.EndOfMessage, f[^1]);
    }

    [Fact]
    public void SetDPrsSsid_BuildsCommand1A05_0295()
    {
        byte[] f = _b.SetDPrsSsid(0x0A);
        Assert.Equal(new byte[] { 0xFE, 0xFE, 0xA4, 0xE0, 0x1A, 0x05, 0x02, 0x95, 0x0A, 0xFD }, f);
    }

    [Fact]
    public void SetDPrsSymbolNo1_KeepsSymbolCharacters()
    {
        byte[] f = _b.SetDPrsSymbolNo1("/>");
        // FE FE A4 E0 1A 05 02 91 '/' '>' FD
        Assert.Equal(new byte[] { 0xFE, 0xFE, 0xA4, 0xE0, 0x1A, 0x05, 0x02, 0x91, 0x2F, 0x3E, 0xFD }, f);
    }
}

/// <summary>Encode side (transmitting a manually-entered position) — the exact inverse
/// of the decoders, verified by round-tripping and by matching the known byte vectors.</summary>
public class DPrsEncodeTests
{
    [Theory]
    [InlineData(40.446116, -87.65)]
    [InlineData(-33.8688, 151.2093)]   // Sydney (S, E)
    [InlineData(51.5074, -0.1278)]     // London (N, W, sub-1° longitude)
    [InlineData(0.0, 0.0)]
    public void EncodeThenDecode_RoundTripsLatLon(double lat, double lon)
    {
        double? rtLat = DPrsPositionCodec.DecodeLatitude(DPrsPositionCodec.EncodeLatitude(lat));
        double? rtLon = DPrsPositionCodec.DecodeLongitude(DPrsPositionCodec.EncodeLongitude(lon));
        Assert.Equal(lat, rtLat!.Value, 4);   // 0.001 minute ≈ ~1.8 m; 4 dp is well within
        Assert.Equal(lon, rtLon!.Value, 4);
    }

    [Fact]
    public void EncodeLatLon_MatchesVerifiedVectors()
    {
        Assert.Equal(new byte[] { 0x40, 0x26, 0x76, 0x70, 0x01 }, DPrsPositionCodec.EncodeLatitude(40.446116));
        Assert.Equal(new byte[] { 0x00, 0x87, 0x39, 0x00, 0x00, 0x00 }, DPrsPositionCodec.EncodeLongitude(-87.65));
    }

    [Fact]
    public void EncodeManualPosition_FfAltitudeWhenNull_EncodedWhenGiven()
    {
        byte[] noAlt = DPrsPositionCodec.EncodeManualPosition(10, 20, null);
        Assert.Equal(15, noAlt.Length);
        Assert.Equal(new byte[] { 0xFF, 0xFF, 0xFF, 0xFF }, noAlt[11..15]);

        byte[] withAlt = DPrsPositionCodec.EncodeManualPosition(10, 20, 123.4);
        Assert.Equal(123.4, DPrsPositionCodec.DecodeAltitudeMeters(withAlt.AsSpan(11, 4))!.Value, 3);
    }
}

/// <summary>End-to-end dispatch: a 23 00 / 20 03 reply from the radio flows through
/// CivFrameParser → Transceiver.ApplyFrame → the typed events, decoded by DPrsPositionCodec.</summary>
public class DPrsTransceiverTests
{
    [Fact]
    public async System.Threading.Tasks.Task MyPositionReply_RaisesMyPositionReceived()
    {
        var transport = new FakeCivTransport();
        var tx = new Transceiver(transport, RadioModel.IC705);
        await tx.ConnectAsync();

        MyPosition? got = null;
        tx.MyPositionReceived += (_, p) => got = p;

        // FE FE E0 A4 23 00 <lat5 lon6 alt4 course2 speed3 date7> FD
        var payload = Concat(
            new byte[] { 0xFE, 0xFE, 0xE0, 0xA4, 0x23, 0x00 },
            new byte[] { 0x40, 0x26, 0x76, 0x70, 0x01 },                 // N 40°26.767'
            new byte[] { 0x00, 0x87, 0x39, 0x00, 0x00, 0x00 },           // W 087°39.000'
            new byte[] { 0x00, 0x01, 0x23, 0x00 },                       // 12.3 m
            new byte[] { 0x00, 0x90 },                                   // 090°
            new byte[] { 0x00, 0x00, 0x00 },                             // 0 km/h
            new byte[] { 0x20, 0x26, 0x12, 0x05, 0x00, 0x00, 0x00 },     // 2026-12-05
            new byte[] { 0xFD });
        transport.SimulateIncoming(payload);
        await System.Threading.Tasks.Task.Delay(50);

        Assert.NotNull(got);
        Assert.True(got!.HasFix);
        Assert.Equal(40.446116, got.Latitude!.Value, 5);
        Assert.Equal(-87.65, got.Longitude!.Value, 5);
        Assert.Same(got, tx.LastMyPosition);
    }

    [Fact]
    public async System.Threading.Tasks.Task DPrsPositionPush_RaisesDPrsStationReceived()
    {
        var transport = new FakeCivTransport();
        var tx = new Transceiver(transport, RadioModel.IC705);
        await tx.ConnectAsync();

        DPrsStation? got = null;
        tx.DPrsStationReceived += (_, s) => got = s;

        // FE FE E0 A4 20 03 02 00 <callsign9 symbol2 lat5 lon6> FD  (02 = auto-output, 00 = position)
        var payload = Concat(
            new byte[] { 0xFE, 0xFE, 0xE0, 0xA4, 0x20, 0x03, 0x02, 0x00 },
            Encoding.ASCII.GetBytes("JA1ABC   "),                        // 9 chars
            Encoding.ASCII.GetBytes("/>"),
            new byte[] { 0x40, 0x26, 0x76, 0x70, 0x01 },
            new byte[] { 0x00, 0x87, 0x39, 0x00, 0x00, 0x00 },
            new byte[] { 0xFD });
        transport.SimulateIncoming(payload);
        await System.Threading.Tasks.Task.Delay(50);

        Assert.NotNull(got);
        Assert.Equal("JA1ABC", got!.Callsign);
        Assert.Equal(40.446116, got.Latitude!.Value, 5);
        Assert.Same(got, tx.LastDPrsStation);
    }

    [Fact]
    public async System.Threading.Tasks.Task SetGpsTxMode_RefusedWhileTransmitInhibited_ButOffAllowed()
    {
        var transport = new FakeCivTransport();
        var tx = new Transceiver(transport, RadioModel.IC705) { TransmitInhibited = true };
        await tx.ConnectAsync();

        // Enabling D-PRS beaconing is refused (it would let the radio key).
        bool enabled = await tx.SetGpsTxModeAsync(CivCommands.GpsTxDPrs);
        Assert.False(enabled);
        Assert.DoesNotContain(transport.WrittenFrames,
            f => f.Length > 7 && f[4] == CivCommands.MemorySetMenu && f[7] == CivCommands.GpsTxModeLo);

        // Turning it OFF is always allowed.
        bool off = await tx.SetGpsTxModeAsync(CivCommands.GpsTxOff);
        Assert.True(off);
        Assert.Contains(transport.WrittenFrames,
            f => f.Length > 8 && f[7] == CivCommands.GpsTxModeLo && f[8] == CivCommands.GpsTxOff);
    }

    private static byte[] Concat(params byte[][] parts)
    {
        int n = 0;
        foreach (var p in parts) n += p.Length;
        var r = new byte[n];
        int i = 0;
        foreach (var p in parts) { Array.Copy(p, 0, r, i, p.Length); i += p.Length; }
        return r;
    }
}

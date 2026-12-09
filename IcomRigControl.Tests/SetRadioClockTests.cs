using System;
using System.Linq;
using System.Threading.Tasks;
using IcomRigControl.CivEngine;
using IcomRigControl.RigModel;
using IcomRigControl.Services;
using Xunit;

namespace IcomRigControl.Tests;

/// Set Radio Clock: the BCD encoders, the per-radio CI-V Time-Set frames (item numbers
/// DIFFER per radio — grounded on the IC-705 and IC-7300MK2 CI-V references), the pure
/// local-time/offset helper, and the source-picking service. Bytes are asserted against
/// the grounded layout: date = 4 BCD YYYYMMDD, time = 2 BCD HHMM, UTC offset = 2 BCD HHMM
/// + sign (00=+, 01=−).
public class SetRadioClockTests
{
    // ── BCD encoders ────────────────────────────────────────────────────────────
    [Fact]
    public void EncodeDate_PacksYyyyMmDd()
    {
        Assert.Equal(new byte[] { 0x20, 0x26, 0x12, 0x08 }, BcdCodec.EncodeDate(2026, 12, 8));
        Assert.Equal(new byte[] { 0x20, 0x00, 0x01, 0x01 }, BcdCodec.EncodeDate(2000, 1, 1));
    }

    [Fact]
    public void EncodeTime_PacksHhMm_24Hour()
    {
        Assert.Equal(new byte[] { 0x13, 0x05 }, BcdCodec.EncodeTime(13, 5));
        Assert.Equal(new byte[] { 0x00, 0x00 }, BcdCodec.EncodeTime(0, 0));
        Assert.Equal(new byte[] { 0x23, 0x59 }, BcdCodec.EncodeTime(23, 59));
    }

    [Fact]
    public void EncodeUtcOffset_SignByte_00Plus_01Minus()
    {
        // US Eastern standard = UTC−5:00 -> 05 00 01
        Assert.Equal(new byte[] { 0x05, 0x00, 0x01 }, BcdCodec.EncodeUtcOffset(TimeSpan.FromHours(-5)));
        // UTC+1:00 -> 01 00 00
        Assert.Equal(new byte[] { 0x01, 0x00, 0x00 }, BcdCodec.EncodeUtcOffset(TimeSpan.FromHours(1)));
        // UTC+5:30 (India) -> 05 30 00
        Assert.Equal(new byte[] { 0x05, 0x30, 0x00 }, BcdCodec.EncodeUtcOffset(new TimeSpan(5, 30, 0)));
        // UTC exactly -> 00 00 00 (plus)
        Assert.Equal(new byte[] { 0x00, 0x00, 0x00 }, BcdCodec.EncodeUtcOffset(TimeSpan.Zero));
    }

    [Fact]
    public void Bcd_RoundTrips()
    {
        var (y, mo, d) = BcdCodec.DecodeDate(BcdCodec.EncodeDate(2026, 12, 8));
        Assert.Equal((2026, 12, 8), (y, mo, d));
        var (h, mi) = BcdCodec.DecodeTime(BcdCodec.EncodeTime(13, 5));
        Assert.Equal((13, 5), (h, mi));
        Assert.Equal(TimeSpan.FromHours(-5), BcdCodec.DecodeUtcOffset(BcdCodec.EncodeUtcOffset(TimeSpan.FromHours(-5))));
        Assert.Equal(new TimeSpan(5, 30, 0), BcdCodec.DecodeUtcOffset(BcdCodec.EncodeUtcOffset(new TimeSpan(5, 30, 0))));
    }

    // ── Per-radio CI-V Time-Set frames ──────────────────────────────────────────
    private static readonly DateTime Local = new(2026, 12, 8, 13, 5, 0);
    private static readonly TimeSpan Off = TimeSpan.FromHours(-5);

    [Theory]
    [InlineData(RadioModel.IC7300,    0x94, 0x00, 0x94, 0x00, 0x95, 0x00, 0x96)]
    [InlineData(RadioModel.IC7300MK2, 0xB6, 0x01, 0x32, 0x01, 0x33, 0x01, 0x36)]
    [InlineData(RadioModel.IC705,     0xA4, 0x01, 0x65, 0x01, 0x66, 0x01, 0x70)]
    public async Task SetClockAsync_WritesModelSpecificTimeSetFrames(
        RadioModel model, byte addr,
        byte dHi, byte dLo, byte tHi, byte tLo, byte uHi, byte uLo)
    {
        var transport = new FakeCivTransport();
        var tx = new Transceiver(transport, model);
        await tx.ConnectAsync();

        await tx.SetClockAsync(Local, Off);

        var frames = transport.WrittenFrames;
        Assert.Equal(3, frames.Count);
        // Date:  FE FE <addr> E0 1A 05 <dHi> <dLo> 20 26 12 08 FD
        Assert.Equal(new byte[] { 0xFE, 0xFE, addr, 0xE0, 0x1A, 0x05, dHi, dLo, 0x20, 0x26, 0x12, 0x08, 0xFD }, frames[0]);
        // Time:  ... <tHi> <tLo> 13 05 FD
        Assert.Equal(new byte[] { 0xFE, 0xFE, addr, 0xE0, 0x1A, 0x05, tHi, tLo, 0x13, 0x05, 0xFD }, frames[1]);
        // UTC:   ... <uHi> <uLo> 05 00 01 FD   (−5:00 -> 05 00 + sign 01)
        Assert.Equal(new byte[] { 0xFE, 0xFE, addr, 0xE0, 0x1A, 0x05, uHi, uLo, 0x05, 0x00, 0x01, 0xFD }, frames[2]);
    }

    [Theory]
    [InlineData(RadioModel.IC7300, false)]
    [InlineData(RadioModel.IC7300MK2, true)]
    [InlineData(RadioModel.IC705, true)]
    public void HasNtpSetting_OnlyMk2And705(RadioModel model, bool expected)
    {
        var tx = new Transceiver(new FakeCivTransport(), model);
        Assert.Equal(expected, tx.HasNtpSetting);
    }

    // ── Pure local-time/offset helper ───────────────────────────────────────────
    [Fact]
    public void RadioClock_LocalFor_AppliesZoneOffset()
    {
        var eastern = TimeZoneInfo.CreateCustomTimeZone("t5w", TimeSpan.FromHours(-5), "UTC-5", "UTC-5");
        var utc = new DateTime(2026, 12, 8, 18, 5, 0, DateTimeKind.Utc);
        var (local, offset) = RadioClock.LocalFor(utc, eastern);
        Assert.Equal(new DateTime(2026, 12, 8, 13, 5, 0), local);
        Assert.Equal(TimeSpan.FromHours(-5), offset);
    }

    // ── Source-picking service ──────────────────────────────────────────────────
    [Fact]
    public async Task Service_PcSource_SetsClockFromInjectedClockAndZone()
    {
        var transport = new FakeCivTransport();
        var tx = new Transceiver(transport, RadioModel.IC7300);
        await tx.ConnectAsync();

        var fixedUtc = new DateTime(2026, 12, 8, 18, 5, 0, DateTimeKind.Utc);
        var eastern = TimeZoneInfo.CreateCustomTimeZone("t5w", TimeSpan.FromHours(-5), "UTC-5", "UTC-5");
        var service = new RadioClockService(tx, () => fixedUtc, eastern);

        var result = await service.SetAsync(ClockSource.Pc);

        Assert.True(result.Ok);
        Assert.Equal(new DateTime(2026, 12, 8, 13, 5, 0), result.LocalSet);
        Assert.Equal(3, transport.WrittenFrames.Count);
        // Date frame carries 2026-12-08 in BCD.
        Assert.Equal(new byte[] { 0x20, 0x26, 0x12, 0x08 }, transport.WrittenFrames[0].Skip(8).Take(4).ToArray());
    }

    [Fact]
    public async Task Service_GpsSource_OnNon705_FailsCleanly()
    {
        var tx = new Transceiver(new FakeCivTransport(), RadioModel.IC7300);
        await tx.ConnectAsync();
        var result = await new RadioClockService(tx).SetAsync(ClockSource.Gps);
        Assert.False(result.Ok);
        Assert.Contains("IC-705", result.Message);
    }

    [Fact]
    public async Task Service_GpsSource_On705WithNoFix_FailsCleanly()
    {
        var tx = new Transceiver(new FakeCivTransport(), RadioModel.IC705);
        await tx.ConnectAsync();
        var result = await new RadioClockService(tx).SetAsync(ClockSource.Gps);
        Assert.False(result.Ok);
        Assert.Contains("No GPS time", result.Message);
    }
}

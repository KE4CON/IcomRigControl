using IcomRigControl.CivEngine;
using Xunit;

namespace IcomRigControl.Tests;

public class MeterDecoderTests
{
    [Theory]
    [InlineData(new byte[] { 0x00, 0x00 }, 0)]
    [InlineData(new byte[] { 0x01, 0x20 }, 120)]
    [InlineData(new byte[] { 0x02, 0x41 }, 241)]
    [InlineData(new byte[] { 0x02, 0x55 }, 255)]
    public void DecodeRawLevel_ReturnsCorrectInteger(byte[] data, int expected)
    {
        var result = MeterDecoder.DecodeRawLevel(data);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void DecodeSMeter_ZeroRaw_IsS0_AtMinus127dBm()
    {
        var (sUnit, dBm) = MeterDecoder.DecodeSMeter(new byte[] { 0x00, 0x00 });
        Assert.Equal(0, sUnit);
        // S0 = S9 (-73dBm) minus nine 6dB S-units = -127 dBm.
        Assert.Equal(-127.0, dBm, precision: 0);
    }

    [Fact]
    public void DecodeSMeter_120Raw_IsS9_AtMinus73dBm()
    {
        var (sUnit, dBm) = MeterDecoder.DecodeSMeter(new byte[] { 0x01, 0x20 });
        Assert.Equal(9, sUnit);
        // The universal S9 reference is -73 dBm.
        Assert.Equal(-73.0, dBm, precision: 0);
    }

    [Fact]
    public void DecodeSMeter_241Raw_IsS9Plus60_AtMinus13dBm()
    {
        var (sUnit, dBm) = MeterDecoder.DecodeSMeter(new byte[] { 0x02, 0x41 });
        Assert.Equal(9, sUnit);
        // S9+60dB = -73 + 60 = -13 dBm. A received-signal dBm must be negative;
        // the previous code produced an impossible +41 dBm here.
        Assert.Equal(-13.0, dBm, precision: 0);
        Assert.True(dBm < 0);
    }

    [Fact]
    public void DecodePercent_MaxRaw_Is100Percent()
    {
        var result = MeterDecoder.DecodePercent(new byte[] { 0x02, 0x55 });
        Assert.Equal(100.0, result, precision: 0);
    }

    [Fact]
    public void DecodePercent_ZeroRaw_IsZeroPercent()
    {
        var result = MeterDecoder.DecodePercent(new byte[] { 0x00, 0x00 });
        Assert.Equal(0.0, result);
    }

    [Fact]
    public void DecodeSwr_ZeroRaw_Is1to1()
    {
        var result = MeterDecoder.DecodeSwr(new byte[] { 0x00, 0x00 });
        Assert.Equal(1.0, result, precision: 1);
    }

    [Fact]
    public void DecodeSwr_HighRaw_IsHighRatio()
    {
        var result = MeterDecoder.DecodeSwr(new byte[] { 0x02, 0x40 });
        Assert.True(result >= 9.0);
    }

    // The IC-705/IC-7300 CI-V reference gives the Vd-meter scale as 0000=0 V, 0075=5 V,
    // 0241=16 V — i.e. 16 V is reached at raw 241, not 255. These pin the grounded points.
    [Fact]
    public void DecodeVoltage_Raw241_Is16Volts()
    {
        var result = MeterDecoder.DecodeVoltage(new byte[] { 0x02, 0x41 }); // 241
        Assert.Equal(16.0, result, precision: 1);
    }

    [Fact]
    public void DecodeVoltage_Raw75_Is5Volts()
    {
        var result = MeterDecoder.DecodeVoltage(new byte[] { 0x00, 0x75 }); // 75
        Assert.Equal(5.0, result, precision: 1);
    }

    [Fact]
    public void DecodeVoltage_ZeroRaw_IsZeroVolts()
    {
        var result = MeterDecoder.DecodeVoltage(new byte[] { 0x00, 0x00 });
        Assert.Equal(0.0, result, precision: 1);
    }

    [Fact]
    public void DecodeCurrent_MaxRaw_Is25Amps()
    {
        var result = MeterDecoder.DecodeCurrent(new byte[] { 0x02, 0x55 });
        Assert.Equal(25.0, result, precision: 0);
    }
}

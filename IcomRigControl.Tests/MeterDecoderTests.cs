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

    // Po meter (15 11) is NON-LINEAR, identical on all three radios:
    // 0000=0%, 0143=50%, 0213=100%. Grounded on all three CI-V references.
    [Theory]
    [InlineData(new byte[] { 0x00, 0x00 }, 0.0)]
    [InlineData(new byte[] { 0x01, 0x43 }, 50.0)]   // raw 143 = 50%
    [InlineData(new byte[] { 0x02, 0x13 }, 100.0)]  // raw 213 = 100%
    [InlineData(new byte[] { 0x02, 0x55 }, 100.0)]  // above 213 stays 100%
    public void DecodePower_MatchesNonLinearScale(byte[] data, double expected)
        => Assert.Equal(expected, MeterDecoder.DecodePower(data), precision: 0);

    // ALC meter (15 13): 0000=Minimum, 0120=Maximum (identical on all three). The old
    // raw/255 formula read full-scale ALC (raw 120) as only ~47%.
    [Theory]
    [InlineData(new byte[] { 0x00, 0x00 }, 0.0)]
    [InlineData(new byte[] { 0x00, 0x60 }, 50.0)]   // raw 60 = half of max(120)
    [InlineData(new byte[] { 0x01, 0x20 }, 100.0)]  // raw 120 = Maximum
    [InlineData(new byte[] { 0x02, 0x55 }, 100.0)]  // above 120 stays 100%
    public void DecodeAlc_MaxesAt120(byte[] data, double expected)
        => Assert.Equal(expected, MeterDecoder.DecodeAlc(data), precision: 0);

    [Fact]
    public void DecodeSwr_ZeroRaw_Is1to1()
    {
        var result = MeterDecoder.DecodeSwr(new byte[] { 0x00, 0x00 });
        Assert.Equal(1.0, result, precision: 1);
    }

    // SWR curve: the four low points are grounded byte-identically on all three CI-V
    // references (0=1.0, 48=1.5, 80=2.0, 120=3.0); the top anchor 240=6.0 is from Hamlib's
    // measured cal table (the references publish nothing above SWR 3.0).
    [Theory]
    [InlineData(new byte[] { 0x00, 0x48 }, 1.5)]   // raw 48 = SWR 1.5 (grounded)
    [InlineData(new byte[] { 0x00, 0x80 }, 2.0)]   // raw 80 = SWR 2.0 (grounded)
    [InlineData(new byte[] { 0x01, 0x20 }, 3.0)]   // raw 120 = SWR 3.0 (grounded; tuner cutoff)
    public void DecodeSwr_GroundedBreakpoints(byte[] data, double expected)
        => Assert.Equal(expected, MeterDecoder.DecodeSwr(data), precision: 1);

    [Fact]
    public void DecodeSwr_HighRaw_IsHamlibGroundedSix()
    {
        // raw 240 = SWR 6.0 per Hamlib's measured IC-7300/IC-705 cal table (NOT the old
        // fabricated 10.0), and it clamps there above raw 240.
        Assert.Equal(6.0, MeterDecoder.DecodeSwr(new byte[] { 0x02, 0x40 }), precision: 1);
        Assert.Equal(6.0, MeterDecoder.DecodeSwr(new byte[] { 0x02, 0x55 }), precision: 1);
    }

    // Vd meter (15 15) is MODEL-SPECIFIC. IC-705 (battery): 0000=0 V, 0075=5 V, 0241=16 V.
    // Both profiles reach 16 V at raw 241. Grounded on all three CI-V references.
    [Fact]
    public void DecodeVoltage_Ic705_Raw75_Is5Volts()
        => Assert.Equal(5.0, MeterDecoder.DecodeVoltage(new byte[] { 0x00, 0x75 }, MeterProfile.Ic705), precision: 1);

    [Fact]
    public void DecodeVoltage_Ic705_Raw241_Is16Volts()
        => Assert.Equal(16.0, MeterDecoder.DecodeVoltage(new byte[] { 0x02, 0x41 }, MeterProfile.Ic705), precision: 1);

    // IC-7300 family (PSU): 0000=0 V, 0013=10 V, 0241=16 V. The 0-10 V band is compressed
    // into raw 0-13, so raw 13 reads 10 V (where the IC-705 would read ~0.9 V).
    [Fact]
    public void DecodeVoltage_Ic7300_Raw13_Is10Volts()
        => Assert.Equal(10.0, MeterDecoder.DecodeVoltage(new byte[] { 0x00, 0x13 }, MeterProfile.Ic7300Family), precision: 1);

    [Fact]
    public void DecodeVoltage_Ic7300_Raw241_Is16Volts()
        => Assert.Equal(16.0, MeterDecoder.DecodeVoltage(new byte[] { 0x02, 0x41 }, MeterProfile.Ic7300Family), precision: 1);

    [Fact]
    public void DecodeVoltage_Models_DifferAtRaw13()
    {
        var v705 = MeterDecoder.DecodeVoltage(new byte[] { 0x00, 0x13 }, MeterProfile.Ic705);     // ~0.86 V
        var v7300 = MeterDecoder.DecodeVoltage(new byte[] { 0x00, 0x13 }, MeterProfile.Ic7300Family); // 10 V
        Assert.True(v7300 - v705 > 8.0, $"models should differ sharply at raw 13 (705={v705}, 7300={v7300})");
    }

    [Fact]
    public void DecodeVoltage_BothModels_ZeroRaw_IsZeroVolts()
    {
        Assert.Equal(0.0, MeterDecoder.DecodeVoltage(new byte[] { 0x00, 0x00 }, MeterProfile.Ic705), precision: 1);
        Assert.Equal(0.0, MeterDecoder.DecodeVoltage(new byte[] { 0x00, 0x00 }, MeterProfile.Ic7300Family), precision: 1);
    }

    // Id meter (15 16) is MODEL-SPECIFIC. IC-705 (QRP): 0000=0 A, 0121=2 A, 0241=4 A.
    [Fact]
    public void DecodeCurrent_Ic705_Raw121_Is2Amps()
        => Assert.Equal(2.0, MeterDecoder.DecodeCurrent(new byte[] { 0x01, 0x21 }, MeterProfile.Ic705), precision: 1);

    [Fact]
    public void DecodeCurrent_Ic705_Raw241_Is4Amps()
        => Assert.Equal(4.0, MeterDecoder.DecodeCurrent(new byte[] { 0x02, 0x41 }, MeterProfile.Ic705), precision: 1);

    // IC-7300 family (100 W): 0000=0 A, 0097=10 A, 0146=15 A, 0241=25 A.
    [Fact]
    public void DecodeCurrent_Ic7300_Raw97_Is10Amps()
        => Assert.Equal(10.0, MeterDecoder.DecodeCurrent(new byte[] { 0x00, 0x97 }, MeterProfile.Ic7300Family), precision: 1);

    [Fact]
    public void DecodeCurrent_Ic7300_Raw241_Is25Amps()
        => Assert.Equal(25.0, MeterDecoder.DecodeCurrent(new byte[] { 0x02, 0x41 }, MeterProfile.Ic7300Family), precision: 1);

    // The old single raw/255*25 formula read a full-scale IC-705 (raw 241) as ~23.6 A; the
    // model-aware decode now correctly reads 4 A — a large, honesty-critical difference.
    [Fact]
    public void DecodeCurrent_Ic705_FullScale_IsNot25Amps()
    {
        var a = MeterDecoder.DecodeCurrent(new byte[] { 0x02, 0x41 }, MeterProfile.Ic705);
        Assert.True(a < 5.0, $"IC-705 full-scale Id must be ~4 A, got {a}");
    }
}

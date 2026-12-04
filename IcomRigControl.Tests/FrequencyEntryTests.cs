using IcomRigControl.RigModel;
using Xunit;

namespace IcomRigControl.Tests;

public class FrequencyEntryTests
{
    // IC-7300 / MK2 HF coverage.
    private static readonly long HfMin = BandPlan.CoverageHz(RadioModel.IC7300).MinHz;
    private static readonly long HfMax = BandPlan.CoverageHz(RadioModel.IC7300).MaxHz;
    // IC-705 full coverage (reaches UHF).
    private static readonly long VhfMin = BandPlan.CoverageHz(RadioModel.IC705).MinHz;
    private static readonly long VhfMax = BandPlan.CoverageHz(RadioModel.IC705).MaxHz;

    [Theory]
    [InlineData("14.074", 14_074_000)]      // MHz with decimal — the easy way
    [InlineData("14.0740", 14_074_000)]     // extra trailing zero, same result
    [InlineData("14.074000", 14_074_000)]   // many trailing zeros, same result
    [InlineData("14074000", 14_074_000)]    // full Hz number
    [InlineData("14074", 14_074_000)]       // kHz
    [InlineData("14", 14_000_000)]          // whole MHz
    [InlineData("7.074", 7_074_000)]
    [InlineData("7074", 7_074_000)]         // kHz → 7.074 MHz
    [InlineData("3.5", 3_500_000)]
    [InlineData("  14.074  ", 14_074_000)]  // surrounding whitespace
    [InlineData("14,074,000", 14_074_000)]  // commas
    public void ParsesForgivingly_OnHf(string input, long expectedHz)
    {
        Assert.Equal(expectedHz, FrequencyEntry.ParseToHz(input, HfMin, HfMax));
    }

    [Theory]
    [InlineData("146.52", 146_520_000)]     // 2 m FM calling, MHz
    [InlineData("146520000", 146_520_000)]  // same as Hz
    [InlineData("435.0", 435_000_000)]      // 70 cm center
    [InlineData("144", 144_000_000)]        // whole MHz
    public void ParsesVhfUhf_OnIc705(string input, long expectedHz)
    {
        Assert.Equal(expectedHz, FrequencyEntry.ParseToHz(input, VhfMin, VhfMax));
    }

    [Fact]
    public void VhfFrequency_IsRejected_OnHfOnlyRadio()
    {
        // 146.52 MHz is out of the IC-7300's coverage, so no interpretation fits.
        Assert.Null(FrequencyEntry.ParseToHz("146.52", HfMin, HfMax));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("abc")]
    [InlineData("0")]
    [InlineData("-14.074")]
    [InlineData("0.001")]        // 0.001 MHz / 1 Hz etc. — below the 30 kHz floor
    [InlineData("90000000")]     // 90 MHz as Hz — above the IC-7300's 74.8 MHz ceiling
    public void ReturnsNull_OnJunkOrOutOfRange(string input)
    {
        Assert.Null(FrequencyEntry.ParseToHz(input, HfMin, HfMax));
    }

    [Fact]
    public void NullInput_ReturnsNull()
    {
        Assert.Null(FrequencyEntry.ParseToHz(null, HfMin, HfMax));
    }
}

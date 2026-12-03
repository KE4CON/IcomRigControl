using System.Linq;
using IcomRigControl.RigModel;
using Xunit;

namespace IcomRigControl.Tests;

public class BandPlanTests
{
    [Fact]
    public void Ic7300_CoversHfPlus6m_ButNotVhfUhf()
    {
        var bands = BandPlan.ForModel(RadioModel.IC7300).Select(b => b.Label).ToList();

        Assert.Equal(
            new[] { "160m", "80m", "60m", "40m", "30m", "20m", "17m", "15m", "12m", "10m", "6m" },
            bands);
        Assert.DoesNotContain("2m", bands);
        Assert.DoesNotContain("70cm", bands);
    }

    [Fact]
    public void Ic7300Mk2_HasSameBandsAsIc7300()
    {
        var a = BandPlan.ForModel(RadioModel.IC7300).Select(b => b.Label);
        var b = BandPlan.ForModel(RadioModel.IC7300MK2).Select(x => x.Label);
        Assert.Equal(a, b);
    }

    [Fact]
    public void Ic705_AddsVhfUhf()
    {
        var bands = BandPlan.ForModel(RadioModel.IC705).Select(b => b.Label).ToList();

        Assert.Equal(13, bands.Count);
        Assert.Contains("2m", bands);
        Assert.Contains("70cm", bands);
        // VHF/UHF come after HF + 6 m.
        Assert.Equal("2m", bands[11]);
        Assert.Equal("70cm", bands[12]);
    }

    [Theory]
    [InlineData("20m", 14_175_000)]   // midpoint of 14.000–14.350
    [InlineData("40m", 7_150_000)]    // midpoint of 7.000–7.300
    [InlineData("160m", 1_900_000)]
    [InlineData("10m", 28_850_000)]
    [InlineData("6m", 52_000_000)]
    public void CenterHz_IsBandMidpoint(string label, long expectedCenter)
    {
        var band = BandPlan.ForModel(RadioModel.IC705).Single(b => b.Label == label);
        Assert.Equal(expectedCenter, band.CenterHz);
    }

    [Fact]
    public void SixtyMeters_CenterIsTheMiddleChannel_NotADeadMidpoint()
    {
        var band = BandPlan.ForModel(RadioModel.IC7300).Single(b => b.Label == "60m");
        // Channel 3 center frequency (US 60 m), a real usable frequency.
        Assert.Equal(5_357_000, band.CenterHz);
    }

    [Theory]
    [InlineData("2m", 146_000_000)]
    [InlineData("70cm", 435_000_000)]
    public void Ic705_VhfUhfCenters_AreCorrect(string label, long expectedCenter)
    {
        var band = BandPlan.ForModel(RadioModel.IC705).Single(b => b.Label == label);
        Assert.Equal(expectedCenter, band.CenterHz);
    }

    [Fact]
    public void EveryBandCenter_IsWithinThatBandsEdges_AndTheRadioCoverage()
    {
        foreach (var model in new[] { RadioModel.IC7300, RadioModel.IC705 })
        {
            var (minHz, maxHz) = BandPlan.CoverageHz(model);
            foreach (var band in BandPlan.ForModel(model))
            {
                Assert.InRange(band.CenterHz, band.LowHz, band.HighHz);
                Assert.InRange(band.CenterHz, minHz, maxHz);
            }
        }
    }

    [Fact]
    public void Coverage_Ic705_ReachesUhf_Ic7300_DoesNot()
    {
        Assert.True(BandPlan.CoverageHz(RadioModel.IC705).MaxHz >= 450_000_000);
        Assert.True(BandPlan.CoverageHz(RadioModel.IC7300).MaxHz < 100_000_000);
    }
}

using System;
using IcomRigControl.RigModel;
using Xunit;

namespace IcomRigControl.Tests;

public class MeterBarsTests
{
    private static MeterSnapshot Snap(double po = 0, double swr = 1, double alc = 0, double vd = 0, double id = 0) =>
        new(DateTimeOffset.UnixEpoch, 14_074_000, "USB", -73, 9, po, swr, alc, vd, id);

    [Theory]
    [InlineData(0, 0, 0.0)]
    [InlineData(9, 0, 0.6)]
    [InlineData(9, 30, 0.8)]
    [InlineData(9, 60, 1.0)]
    [InlineData(9, 90, 1.0)]
    public void SMeter_GivesS9_SixtyPercent_AndPlus60_Full(int s, double over, double expected)
        => Assert.Equal(expected, MeterBars.SMeter(s, over), 3);

    [Fact]
    public void SMeter_BelowS9_IsProportional()
        => Assert.Equal(0.2, MeterBars.SMeter(3, 0), 3);

    [Theory]
    [InlineData(1.0, 0.0)]
    [InlineData(1.5, 0.25)]
    [InlineData(2.0, 0.45)]
    [InlineData(3.0, 0.67)]
    [InlineData(5.0, 1.0)]
    [InlineData(9.9, 1.0)]
    public void Swr_ScaleBreakpoints(double ratio, double expected) => Assert.Equal(expected, MeterBars.Swr(ratio), 3);

    [Fact]
    public void Swr_RisesWithRatio()
    {
        double last = -1;
        for (double r = 1; r <= 6; r += 0.1)
        {
            double f = MeterBars.Swr(r);
            Assert.True(f >= last, $"SWR bar fell at {r:0.0}");
            last = f;
        }
    }

    [Fact]
    public void Ic705_UsesItsOwnPowerAndCurrentScales()
    {
        Assert.Equal(10, MeterBars.RatedPowerWatts(RadioModel.IC705));
        Assert.Equal(100, MeterBars.RatedPowerWatts(RadioModel.IC7300));
        Assert.Equal(100, MeterBars.RatedPowerWatts(RadioModel.IC7300MK2));
        Assert.Equal(0.5, MeterBars.Current(2, RadioModel.IC705), 3);
        Assert.Equal(0.08, MeterBars.Current(2, RadioModel.IC7300), 3);
        Assert.Equal(("0", "5 W", "10 W"), MeterBars.ScaleLabels(TxMeter.Power, RadioModel.IC705));
        Assert.Equal(("0", "12.5 A", "25 A"), MeterBars.ScaleLabels(TxMeter.Current, RadioModel.IC7300MK2));
    }

    [Fact]
    public void Fractions_AreClampedToTheBar()
    {
        var s = Snap(po: 150, alc: -5, vd: 30, id: 99);
        Assert.Equal(1, MeterBars.Fraction(TxMeter.Power, s, RadioModel.IC7300));
        Assert.Equal(0, MeterBars.Fraction(TxMeter.Alc, s, RadioModel.IC7300));
        Assert.Equal(1, MeterBars.Fraction(TxMeter.SupplyVoltage, s, RadioModel.IC7300));
        Assert.Equal(1, MeterBars.Fraction(TxMeter.Current, s, RadioModel.IC705));
    }

    [Fact]
    public void ReadingText_ShowsWattsForTheModel()
    {
        Assert.Equal("5 W (50 %)", MeterBars.ReadingText(TxMeter.Power, Snap(po: 50), RadioModel.IC705));
        Assert.Equal("50 W (50 %)", MeterBars.ReadingText(TxMeter.Power, Snap(po: 50), RadioModel.IC7300));
        Assert.Equal("1.8:1", MeterBars.ReadingText(TxMeter.Swr, Snap(swr: 1.8), RadioModel.IC7300));
    }
}

using IcomRigControl.Services;
using Xunit;

namespace IcomRigControl.Tests;

public class ConsoleLayoutHeightsTests
{
    [Theory]
    [InlineData(0)]
    [InlineData(800)]
    [InlineData(1000)]
    public void LaptopSizes_KeepTheApprovedCaps(double height)
    {
        var (knobs, more) = ConsoleLayoutHeights.For(height);
        Assert.Equal(270, knobs);
        Assert.Equal(240, more);
    }

    [Fact]
    public void TallScreen_SharesTheExtraHeight_HalfKnobsQuarterMore()
    {
        var (knobs, more) = ConsoleLayoutHeights.For(1400);
        Assert.Equal(270 + 200, knobs);
        Assert.Equal(240 + 100, more);
    }

    [Theory]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    public void UnmeasuredPanel_KeepsTheCaps(double height)
    {
        var (knobs, more) = ConsoleLayoutHeights.For(height);
        Assert.Equal(270, knobs);
        Assert.Equal(240, more);
    }
}

using System;
using IcomRigControl.Services;
using Xunit;

namespace IcomRigControl.Tests;

/// <summary>
/// Jim, 2026-12-24: knobs turn by circling the mouse round them (not up/down drags), and the filter
/// picture's width label follows the twin PBT (it stayed at the filter width while PBT narrowed it).
/// </summary>
public class KnobTurnAndPbtTests
{
    private const double C = 18; // the center of a 36 x 36 knob

    private static (double X, double Y) OnCircle(double degreesClockwiseFromRight, double r = 30) =>
        (C + r * Math.Cos(degreesClockwiseFromRight * Math.PI / 180), C + r * Math.Sin(degreesClockwiseFromRight * Math.PI / 180));

    private static double Turn(double fromDeg, double toDeg)
    {
        var a = OnCircle(fromDeg); var b = OnCircle(toDeg);
        return KnobTurn.PositionChange(C, C, a.X, a.Y, b.X, b.Y);
    }

    [Fact]
    public void Clockwise_TurnsUp_AntiClockwise_TurnsDown()
    {
        Assert.True(Turn(270, 300) > 0);   // from 12 o'clock towards 1 o'clock
        Assert.True(Turn(300, 270) < 0);
    }

    [Fact]
    public void A270DegreeCircle_IsTheWholeRange()
    {
        double total = 0;
        for (int d = 135; d < 135 + 270; d += 5) total += Turn(d, d + 5);
        Assert.Equal(1.0, total, 6);
    }

    [Fact]
    public void CrossingTheBottomGap_OrTheLeftLine_DoesNotJump()
    {
        Assert.Equal(10 / 270.0, Turn(85, 95), 6);     // through 6 o'clock, the gap at the bottom
        Assert.Equal(10 / 270.0, Turn(175, 185), 6);   // through 9 o'clock, where the angle wraps
        Assert.Equal(-10 / 270.0, Turn(185, 175), 6);
    }

    [Fact]
    public void GrabbingTheKnob_IsNotAMove_AndTheCenterIsIgnored()
    {
        var a = OnCircle(200);
        Assert.Equal(0, KnobTurn.PositionChange(C, C, a.X, a.Y, a.X, a.Y));
        Assert.Equal(0, KnobTurn.PositionChange(C, C, C + 1, C, C, C + 1));   // inside the dead zone
    }

    [Theory]
    [InlineData(0, 0, 2400)]          // centered: the whole filter
    [InlineData(0.5, 0.5, 2400)]      // both moved together: same width, just shifted
    [InlineData(-0.8, -0.8, 2400)]
    [InlineData(0.5, 0, 1800)]        // one knob half way: a quarter of the filter cut off
    [InlineData(0, -0.5, 1800)]
    [InlineData(-0.5, 0.5, 1200)]     // moved apart the other way still narrows: never wider than the filter
    [InlineData(1, -1, 0)]            // fully apart: closed
    public void PbtPassedHz_IsTheOverlap(double pbt1, double pbt2, int expected) =>
        Assert.Equal(expected, ControlReadouts.PbtPassedHz(2400, pbt1, pbt2));

    [Fact]
    public void PassbandCaption_SaysWhatGetsThrough_OnceNarrowed()
    {
        Assert.Equal("2.4 kHz wide", ControlReadouts.PassbandCaption(2400, 0, 0));
        Assert.Equal("2.4 kHz wide", ControlReadouts.PassbandCaption(2400, 0.3, 0.3));
        Assert.Equal("≈ 1.8 kHz getting through (2.4 kHz filter)", ControlReadouts.PassbandCaption(2400, 0.5, 0));
        Assert.Equal("≈ 250 Hz getting through (500 Hz filter)", ControlReadouts.PassbandCaption(500, 0, -1));
        Assert.Equal("1.35 kHz wide", ControlReadouts.PassbandCaption(1350, 0, 0));
    }

    [Fact]
    public void EdgeShifts_LowMovesByTheLargerShift_HighByTheSmaller()
    {
        Assert.Equal((0.4, -0.2), ControlReadouts.PbtEdgeShifts(-0.2, 0.4));
        Assert.Equal((1.0, -1.0), ControlReadouts.PbtEdgeShifts(5, -5));   // clamped
    }
}

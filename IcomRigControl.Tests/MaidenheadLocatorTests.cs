using IcomRigControl.Services;
using Xunit;

namespace IcomRigControl.Tests;

/// <summary>
/// Tests for MaidenheadLocator, focused on FromLatLon (the encoder used by Auto-grid-from-GPS).
/// Grounded, not merely self-consistent: the Munich case is the Wikipedia Maidenhead worked
/// example (48.146°N, 11.625°E ⇒ JN58td), and the Illinois case is the exact coordinate used by
/// the D-PRS position tests (N 40°26.767′, W 087°39.000′). Round-trip and 4-char cases guard the
/// encoder against the existing decoder.
/// </summary>
public class MaidenheadEncoderTests
{
    [Fact]
    public void FromLatLon_Munich_IsJN58td()
    {
        // Wikipedia worked example — the authoritative external check.
        Assert.Equal("JN58td", MaidenheadLocator.FromLatLon(48.146, 11.625));
    }

    [Fact]
    public void FromLatLon_FourChar_DropsSubsquare()
    {
        Assert.Equal("JN58", MaidenheadLocator.FromLatLon(48.146, 11.625, 4));
    }

    [Fact]
    public void FromLatLon_IllinoisDPrsVector_IsEN60ek()
    {
        // N 40°26.767′, W 087°39.000′  →  (40.44611, -87.65), the D-PRS test coordinate.
        string? grid = MaidenheadLocator.FromLatLon(40.0 + 26.767 / 60.0, -(87.0 + 39.0 / 60.0));
        Assert.Equal("EN60ek", grid);
    }

    [Theory]
    [InlineData(48.146, 11.625)]
    [InlineData(40.44611, -87.65)]
    [InlineData(-33.8688, 151.2093)]   // Sydney (southern + eastern)
    [InlineData(0.0, 0.0)]             // null island
    public void FromLatLon_RoundTripsThroughToLatLon_WithinOneSubsquare(double lat, double lon)
    {
        string? grid = MaidenheadLocator.FromLatLon(lat, lon);
        Assert.NotNull(grid);
        var back = MaidenheadLocator.ToLatLon(grid);
        Assert.NotNull(back);
        // Decoding returns the subsquare CENTER, so the recovered point is within half a
        // subsquare of the input: ±(1/48)° lat, ±(2/48)° lon.
        Assert.True(System.Math.Abs(back!.Value.Latitude - lat) <= 1.0 / 48.0 + 1e-9);
        Assert.True(System.Math.Abs(back.Value.Longitude - lon) <= 2.0 / 48.0 + 1e-9);
    }

    [Theory]
    [InlineData(double.NaN, 10.0)]
    [InlineData(10.0, double.NaN)]
    [InlineData(91.0, 0.0)]
    [InlineData(0.0, 181.0)]
    [InlineData(-90.1, 0.0)]
    public void FromLatLon_InvalidInput_ReturnsNull(double lat, double lon)
    {
        Assert.Null(MaidenheadLocator.FromLatLon(lat, lon));
    }

    [Fact]
    public void FromLatLon_Extremes_StayInRange()
    {
        // The exact upper edges must not overflow past field 'R'.
        Assert.StartsWith("RR", MaidenheadLocator.FromLatLon(90.0, 180.0)!);
        Assert.StartsWith("AA", MaidenheadLocator.FromLatLon(-90.0, -180.0)!);
    }
}

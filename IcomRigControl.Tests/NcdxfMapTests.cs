using System.Linq;
using IcomRigControl.Services;
using Xunit;

namespace IcomRigControl.Tests;

public class MaidenheadLocatorTests
{
    // Grounded against the Wikipedia Maidenhead worked example: Munich 48°08′N 11°36′E ⇒
    // JN58td. Decoding JN58td back gives the CENTER of that subsquare, ≈ (48.146°N, 11.625°E).
    [Fact]
    public void Decodes_WikipediaMunichExample_ToSubsquareCenter()
    {
        var p = MaidenheadLocator.ToLatLon("JN58td");
        Assert.NotNull(p);
        Assert.Equal(48.1458, p!.Value.Latitude, 3);
        Assert.Equal(11.625, p.Value.Longitude, 3);
    }

    [Fact]
    public void IsCaseInsensitive()
    {
        var upper = MaidenheadLocator.ToLatLon("JN58TD");
        var lower = MaidenheadLocator.ToLatLon("jn58td");
        Assert.Equal(upper, lower);
    }

    [Fact]
    public void FourCharLocator_ReturnsSquareCenter()
    {
        // JJ00 SW corner is (0°,0°); the center of a 2°×1° square is (0.5°N, 1°E).
        var p = MaidenheadLocator.ToLatLon("JJ00");
        Assert.NotNull(p);
        Assert.Equal(0.5, p!.Value.Latitude, 6);
        Assert.Equal(1.0, p.Value.Longitude, 6);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    [InlineData("ABC")]       // wrong length
    [InlineData("ZZ00aa")]    // field out of A-R
    [InlineData("JJ0Xaa")]    // square not a digit
    [InlineData("JJ00zz")]    // subsquare out of A-X
    public void BadInput_ReturnsNull_NeverThrows(string? locator)
    {
        Assert.Null(MaidenheadLocator.ToLatLon(locator));
    }
}

public class NcdxfBeaconCoordinateTests
{
    [Fact]
    public void AllEighteenBeacons_DecodeToSaneCoordinates()
    {
        Assert.Equal(18, NcdxfBeacons.All.Count);
        foreach (var b in NcdxfBeacons.All)
        {
            Assert.InRange(b.Latitude, -90.0, 90.0);
            Assert.InRange(b.Longitude, -180.0, 180.0);
            // A valid grid never lands exactly on the null-island fallback.
            Assert.False(b.Latitude == 0.0 && b.Longitude == 0.0,
                $"{b.Callsign} ({b.Grid}) failed to decode");
        }
    }

    // Spot-check a few against the hemisphere their location implies (grounded sanity, not
    // a recalled coordinate): the grid must put each beacon on the right side of the globe.
    [Theory]
    [InlineData("4U1UN",  40.0,  75.0,  -74.0)]  // United Nations, New York — N, W
    [InlineData("OH2B",   50.0,  70.0,   24.0)]  // Finland — far N, E
    [InlineData("LU4AA", -40.0, -25.0,  -58.0)]  // Argentina — S, W
    [InlineData("ZL6B",  -50.0, -30.0,  174.0)]  // New Zealand — S, far E
    public void Beacon_IsInExpectedHemisphere(string call, double latLo, double latHi, double lonApprox)
    {
        var b = NcdxfBeacons.All.FirstOrDefault(x => x.Callsign == call);
        Assert.NotNull(b);
        Assert.InRange(b!.Latitude, latLo, latHi);
        Assert.InRange(b.Longitude, lonApprox - 6.0, lonApprox + 6.0);
    }
}

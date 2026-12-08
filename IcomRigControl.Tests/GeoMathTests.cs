using IcomRigControl.Services;
using Xunit;

namespace IcomRigControl.Tests;

/// <summary>
/// Great-circle geometry — checked against independently known city-pair values so the
/// formulas are verified, not merely self-consistent (never-guess rule).
/// </summary>
public class GeoMathTests
{
    // London (51.5074, -0.1278) to New York (40.7128, -74.0060): ~5570 km great-circle.
    [Fact]
    public void DistanceKm_LondonToNewYork_MatchesKnownValue()
    {
        double km = GeoMath.DistanceKm(51.5074, -0.1278, 40.7128, -74.0060);
        Assert.InRange(km, 5540, 5610);
    }

    [Fact]
    public void DistanceKm_SamePoint_IsZero()
        => Assert.Equal(0, GeoMath.DistanceKm(40, -88, 40, -88), 3);

    // Initial bearing London -> New York is roughly west-north-west, ~288°.
    [Fact]
    public void BearingDeg_LondonToNewYork_IsWestNorthWest()
    {
        double b = GeoMath.BearingDeg(51.5074, -0.1278, 40.7128, -74.0060);
        Assert.InRange(b, 280, 296);
    }

    [Fact]
    public void BearingDeg_DueEast_IsNinety()
    {
        // Along the equator, a point to the east bears ~090°.
        double b = GeoMath.BearingDeg(0, 0, 0, 10);
        Assert.InRange(b, 89.0, 91.0);
    }

    [Fact]
    public void Midpoint_OfEquatorSpan_IsBetweenTheEndpoints()
    {
        var (lat, lon) = GeoMath.Midpoint(0, 0, 0, 40);
        Assert.InRange(lat, -0.01, 0.01);
        Assert.InRange(lon, 19.9, 20.1);
    }

    [Fact]
    public void Midpoint_IsEquidistantFromBothEnds()
    {
        double la1 = 34.05, lo1 = -118.24, la2 = 48.86, lo2 = 2.35;   // LA to Paris
        var (mLat, mLon) = GeoMath.Midpoint(la1, lo1, la2, lo2);
        double d1 = GeoMath.DistanceKm(la1, lo1, mLat, mLon);
        double d2 = GeoMath.DistanceKm(la2, lo2, mLat, mLon);
        Assert.InRange(d1 - d2, -5.0, 5.0);   // halves agree to within a few km
    }
}

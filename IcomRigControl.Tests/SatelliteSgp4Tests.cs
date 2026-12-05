using System;
using System.Collections.Generic;
using IcomRigControl.Services.Satellites;
using Xunit;

namespace IcomRigControl.Tests;

/// <summary>
/// Verifies the hand-rolled SGP4 port against the OFFICIAL SGP4-VER test vectors
/// (Vallado / python-sgp4 tcppver.out) for three near-earth satellites. This is the
/// authoritative check required by the project's never-guess rule: the propagated TEME
/// position/velocity must match the reference implementation, not merely be internally
/// self-consistent.
/// </summary>
public class SatelliteSgp4Tests
{
    // --- Official SGP4-VER TLEs ---
    private const string L1_00005 = "1 00005U 58002B   00179.78495062  .00000023  00000-0  28098-4 0  4753";
    private const string L2_00005 = "2 00005  34.2682 348.7242 1859667 331.7664  19.3264 10.82419157413667";

    private const string L1_06251 = "1 06251U 62025E   06176.82412014  .00008885  00000-0  12808-3 0  3985";
    private const string L2_06251 = "2 06251  58.0579  54.0425 0030035 139.1568 221.1854 15.56387291  6774";

    private const string L1_28057 = "1 28057U 03049A   06177.78615833  .00000060  00000-0  35940-4 0  1836";
    private const string L2_28057 = "2 28057  98.4283 247.6961 0000884  88.1964 271.9322 14.35478080140550";

    // Expected (tsinceMin, x,y,z, vx,vy,vz) rows from tcppver.out.
    public static IEnumerable<object[]> Vectors()
    {
        // 00005
        yield return new object[] { L1_00005, L2_00005, 0.0, 7022.46529266, -1400.08296755, 0.03995155, 1.893841015, 6.405893759, 4.534807250 };
        yield return new object[] { L1_00005, L2_00005, 360.0, -7154.03120202, -3783.17682504, -3536.19412294, 4.741887409, -4.151817765, -2.093935425 };
        yield return new object[] { L1_00005, L2_00005, 1440.0, -938.55923943, -6268.18748831, -4294.02924751, 7.536105209, -0.427127707, 0.989878080 };
        // 06251 (moderate drag)
        yield return new object[] { L1_06251, L2_06251, 0.0, 3988.31022699, 5498.96657235, 0.90055879, -3.290032738, 2.357652820, 6.496623475 };
        yield return new object[] { L1_06251, L2_06251, 120.0, -3935.69800083, 409.10980837, 5471.33577327, -3.374784183, -6.635211043, -1.942056221 };
        yield return new object[] { L1_06251, L2_06251, 480.0, -1115.07959514, 4015.11691491, 5326.99727718, -5.524279443, -4.765738774, 2.402255961 };
        // 28057 (sun-sync LEO)
        yield return new object[] { L1_28057, L2_28057, 0.0, -2715.28237486, -6619.26436889, -0.01341443, -1.008587273, 0.422782003, 7.385272942 };
        yield return new object[] { L1_28057, L2_28057, 240.0, 1483.17364291, 5395.21248786, 4448.65907172, 2.560540387, 4.039025766, -5.736648561 };
        yield return new object[] { L1_28057, L2_28057, 480.0, 411.09332812, -1728.99769152, -6935.45548810, -2.935970964, -6.684085058, 1.492800886 };
    }

    [Theory]
    [MemberData(nameof(Vectors))]
    public void Propagate_MatchesOfficialSgp4VerVectors(
        string l1, string l2, double tsince,
        double x, double y, double z, double vx, double vy, double vz)
    {
        var tle = Tle.Parse(l1, l2);
        var prop = new Sgp4Propagator(tle);
        var s = prop.Propagate(tsince);

        // Reference prints ~1e-8 km; a faithful port matches to well under a meter.
        const double posTol = 1e-3;   // km (1 meter)
        const double velTol = 1e-5;   // km/s
        Assert.Equal(x, s.X, posTol);
        Assert.Equal(y, s.Y, posTol);
        Assert.Equal(z, s.Z, posTol);
        Assert.Equal(vx, s.Vx, velTol);
        Assert.Equal(vy, s.Vy, velTol);
        Assert.Equal(vz, s.Vz, velTol);
    }

    [Fact]
    public void Tle_ParsesFieldsCorrectly()
    {
        var tle = Tle.Parse(L1_00005, L2_00005, "VANGUARD 1");
        Assert.Equal(5, tle.SatelliteNumber);
        Assert.Equal(2000, tle.EpochYear);
        Assert.Equal(0.1859667, tle.Eccentricity, 7);
        Assert.Equal(34.2682, tle.InclinationRad * 180.0 / Math.PI, 4);
        Assert.Equal(10.82419157, tle.MeanMotionRevPerDay, 6);
        // B* " 28098-4" -> 0.28098e-4
        Assert.Equal(0.28098e-4, tle.BStar, 12);
        Assert.False(tle.IsDeepSpace);
    }

    [Fact]
    public void Tle_ExponentField_ParsesSignsAndZero()
    {
        // Fabricate a line 1 with a negative B* and a zero drag term to exercise ParseExp.
        // cols: 54-61 is the B* field.
        string l1 = "1 99999U 00000A   06177.00000000  .00000000  00000-0 -11606-4 0  0001";
        string l2 = "2 99999  51.6000 247.0000 0005000  90.0000 270.0000 15.50000000000010";
        var tle = Tle.Parse(l1, l2);
        Assert.Equal(-0.11606e-4, tle.BStar, 12);

        string l1z = "1 99999U 00000A   06177.00000000  .00000000  00000-0  00000-0 0  0001";
        var tlez = Tle.Parse(l1z, l2);
        Assert.Equal(0.0, tlez.BStar, 15);
    }

    [Fact]
    public void DeepSpace_Tle_IsRejected()
    {
        // Molniya-type 12h orbit: mean motion ~2.0 rev/day -> period ~720 min >= 225.
        string l1 = "1 11111U 00000A   06177.00000000  .00000000  00000-0  00000-0 0  0001";
        string l2 = "2 11111  63.4000 100.0000 7000000 270.0000  16.0000  2.00600000000010";
        var tle = Tle.Parse(l1, l2);
        Assert.True(tle.IsDeepSpace);
        Assert.Throws<NotSupportedException>(() => new Sgp4Propagator(tle));
    }
}

namespace IcomRigControl.CivEngine;

/// <summary>
/// Which radio's meter calibration to apply. The S-meter, Po, SWR and ALC scales are
/// byte-for-byte identical across the IC-7300, IC-7300MK2 and IC-705 (verified against
/// all three CI-V references), but the supply-voltage (Vd) and drain-current (Id) meters
/// differ by model: the IC-705 is a 10 W battery/QRP radio (Vd 0-16 V linear, Id 0-4 A),
/// while the IC-7300 and IC-7300MK2 are 100 W desk radios on a power supply (Vd compressed
/// into the 10-16 V operating region, Id 0-25 A). Grounded on the three references, not
/// assumed — see the cross-model audit notes in CLAUDE.md.
/// </summary>
public enum MeterProfile
{
    /// IC-705 (battery/QRP) Vd and Id scales.
    Ic705,
    /// IC-7300 and IC-7300MK2 (desk/100 W) Vd and Id scales.
    Ic7300Family,
}

/// <summary>
/// Decodes raw CI-V meter level bytes (2-byte BCD, 00 00 to 02 55) into real-world units.
/// All meters share the same 0-255 raw transport scale but map to different physical ranges,
/// and several of those ranges are non-linear and/or model-specific. Every mapping below is
/// grounded on the official IC-7300 / IC-7300MK2 / IC-705 CI-V references.
/// </summary>
public static class MeterDecoder
{
    /// Decode a 2-byte CI-V level value to its raw 0-255 integer.
    public static int DecodeRawLevel(ReadOnlySpan<byte> data)
    {
        if (data.Length < 2) throw new ArgumentException("Meter data must be at least 2 bytes.");
        int hi = ((data[0] >> 4) & 0x0F) * 10 + (data[0] & 0x0F);
        int lo = ((data[1] >> 4) & 0x0F) * 10 + (data[1] & 0x0F);
        return hi * 100 + lo;
    }

    /// Piecewise-linear interpolation across a radio's published calibration breakpoints.
    /// Values at or beyond the first/last breakpoint clamp to that breakpoint's value.
    /// Breakpoints must be sorted ascending by raw.
    private static double Piecewise(int raw, (int raw, double val)[] pts)
    {
        if (raw <= pts[0].raw) return pts[0].val;
        if (raw >= pts[^1].raw) return pts[^1].val;
        for (int i = 0; i < pts.Length - 1; i++)
        {
            var (r0, v0) = pts[i];
            var (r1, v1) = pts[i + 1];
            if (raw >= r0 && raw <= r1)
            {
                double t = (raw - r0) / (double)(r1 - r0);
                return v0 + t * (v1 - v0);
            }
        }
        return pts[^1].val;
    }

    /// S-meter (15 02): 0-255 raw maps to S0-S9+60dB. Identical on all three radios
    /// (0000=S0, 0120=S9, 0241=S9+60dB). dBm anchors on the universal S9 = -73 dBm
    /// standard, 6 dB per S-unit, so S0 = -127 dBm and S9+60dB = -13 dBm. (The raw->S-unit
    /// breakpoints are the hardware-specific part; the S-unit->dBm mapping is the IARU
    /// standard.)
    public static (int sUnit, double dBm) DecodeSMeter(ReadOnlySpan<byte> data)
    {
        int raw = DecodeRawLevel(data);
        if (raw <= 120)
        {
            int sUnit = (int)Math.Round(raw / 120.0 * 9);
            double dBm = -73 + (sUnit - 9) * 6; // S9 = -73dBm, -6dB per S-unit below
            return (sUnit, dBm);
        }
        else
        {
            double over9 = (raw - 120) / (241.0 - 120.0) * 60;
            double dBm = -73 + over9; // dB over S9, measured up from the -73dBm anchor
            return (9, dBm);
        }
    }

    /// Po / RF power-output meter (15 11): NON-LINEAR, identical on all three radios —
    /// 0000=0%, 0143=50%, 0213=100% (and flat at 100% above raw 213). The earlier linear
    /// raw/255 formula under-read power badly (e.g. raw 213 read 84% instead of 100%).
    public static double DecodePower(ReadOnlySpan<byte> data)
        => Piecewise(DecodeRawLevel(data),
            new (int, double)[] { (0, 0.0), (143, 50.0), (213, 100.0), (255, 100.0) });

    /// ALC meter (15 13): 0000=Minimum, 0120=Maximum — identical on all three radios.
    /// Reported as 0-100% of the meter's maximum. The earlier raw/255 formula under-read
    /// ALC by ~2.1x (full-scale ALC at raw 120 read 47% instead of 100%).
    public static double DecodeAlc(ReadOnlySpan<byte> data)
        => Piecewise(DecodeRawLevel(data),
            new (int, double)[] { (0, 0.0), (120, 100.0), (255, 100.0) });

    /// Generic linear 0-100% for level read-backs that genuinely span 0000-0255 linearly
    /// (e.g. noise-reduction / noise-blanker level). Kept for those callers; NOT for the
    /// Po or ALC meters (which are non-linear — use DecodePower / DecodeAlc).
    public static double DecodePercent(ReadOnlySpan<byte> data)
        => Math.Clamp(DecodeRawLevel(data) / 255.0 * 100.0, 0, 100);

    /// SWR meter (15 12): 0-255 raw maps to the SWR ratio on Icom's non-linear curve.
    /// The four low points are GROUNDED and byte-identical on all three CI-V references
    /// (raw 0=SWR1.0, 48=1.5, 80=2.0, 120=3.0) — the references stop there and publish
    /// NOTHING above SWR 3.0. The high anchor (raw 240=SWR6.0) is taken from Hamlib's
    /// measured IC-7300/IC-705 SWR calibration table (rigs/icom/ic7300.c, ic705.c), the
    /// only independent source that grounds the >3.0 region; an earlier guess of 240=10.0
    /// (with a fabricated 170=5.0 point) over-read high SWR and is removed. Clamped to 6.0
    /// for display at the top. (Operationally the 0-3.0 range is what matters — the radio's
    /// own antenna tuner refuses to tune above SWR 3:1.)
    public static double DecodeSwr(ReadOnlySpan<byte> data)
    {
        int raw = DecodeRawLevel(data);
        if (raw <= 0) return 1.0;
        if (raw >= 240) return 6.0;
        (int raw, double swr)[] points =
        {
            (0, 1.0), (48, 1.5), (80, 2.0), (120, 3.0), (240, 6.0)
        };
        for (int i = 0; i < points.Length - 1; i++)
        {
            var (r0, s0) = points[i];
            var (r1, s1) = points[i + 1];
            if (raw >= r0 && raw <= r1)
            {
                double t = (raw - r0) / (double)(r1 - r0);
                return s0 + t * (s1 - s0);
            }
        }
        return 6.0;
    }

    /// Supply-voltage (Vd) meter (15 15), MODEL-SPECIFIC:
    ///  - IC-705 (battery/QRP): 0000=0 V, 0075=5 V, 0241=16 V — essentially linear.
    ///  - IC-7300 / IC-7300MK2 (PSU): 0000=0 V, 0013=10 V, 0241=16 V — the 0-10 V region is
    ///    compressed into raw 0-13 and the useful 10-16 V operating band fills the rest.
    /// The old single raw*16/241 formula was right only for the IC-705; on the 7300/MK2 it
    /// read a ~13.8 V supply as ~10 V. Grounded on all three CI-V references.
    public static double DecodeVoltage(ReadOnlySpan<byte> data, MeterProfile profile)
    {
        int raw = DecodeRawLevel(data);
        return profile == MeterProfile.Ic705
            ? Piecewise(raw, new (int, double)[] { (0, 0.0), (75, 5.0), (241, 16.0) })
            : Piecewise(raw, new (int, double)[] { (0, 0.0), (13, 10.0), (241, 16.0) });
    }

    /// Drain-current (Id) meter (15 16), MODEL-SPECIFIC:
    ///  - IC-705 (battery/QRP): 0000=0 A, 0121=2 A, 0241=4 A.
    ///  - IC-7300 / IC-7300MK2 (100 W): 0000=0 A, 0097=10 A, 0146=15 A, 0241=25 A.
    /// The old raw/255*25 formula read a full-scale IC-705 (raw 241) as ~23.6 A instead of
    /// 4 A. Grounded on all three CI-V references.
    public static double DecodeCurrent(ReadOnlySpan<byte> data, MeterProfile profile)
    {
        int raw = DecodeRawLevel(data);
        return profile == MeterProfile.Ic705
            ? Piecewise(raw, new (int, double)[] { (0, 0.0), (121, 2.0), (241, 4.0) })
            : Piecewise(raw, new (int, double)[] { (0, 0.0), (97, 10.0), (146, 15.0), (241, 25.0) });
    }
}

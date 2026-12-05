using System;
using System.Collections.Generic;

namespace IcomRigControl.Services.Satellites;

/// <summary>
/// One satellite pass over the observer: when it rises (AOS, acquisition of signal), its
/// highest point, and when it sets (LOS, loss of signal), each with azimuth, plus the
/// maximum elevation reached.
/// </summary>
public readonly record struct SatellitePass(
    DateTime AosUtc, double AosAzimuthDeg,
    DateTime MaxUtc, double MaxElevationDeg, double MaxAzimuthDeg,
    DateTime LosUtc, double LosAzimuthDeg)
{
    /// <summary>Duration from AOS to LOS.</summary>
    public TimeSpan Duration => LosUtc - AosUtc;
}

/// <summary>
/// Finds upcoming satellite passes for an observer by stepping an SGP4 propagator forward
/// in time and detecting horizon crossings, then refining each crossing and the peak by
/// bisection / golden-section. Pure computation — no I/O.
/// </summary>
public static class PassPredictor
{
    /// <summary>
    /// Find passes whose maximum elevation reaches at least <paramref name="minMaxElevationDeg"/>
    /// within <paramref name="window"/> starting at <paramref name="startUtc"/>.
    /// </summary>
    /// <param name="coarseStep">Coarse scan step. 30 s reliably catches LEO passes.</param>
    public static IReadOnlyList<SatellitePass> FindPasses(
        Sgp4Propagator sat,
        GeodeticObserver obs,
        DateTime startUtc,
        TimeSpan window,
        double minMaxElevationDeg = 0.0,
        TimeSpan? coarseStep = null)
    {
        var passes = new List<SatellitePass>();
        startUtc = startUtc.ToUniversalTime();
        DateTime end = startUtc + window;
        TimeSpan step = coarseStep ?? TimeSpan.FromSeconds(30);
        if (step <= TimeSpan.Zero) step = TimeSpan.FromSeconds(30);

        DateTime t = startUtc;
        double prevEl = ElevationAt(sat, obs, t);
        DateTime prevT = t;

        while (t < end)
        {
            t += step;
            if (t > end) t = end;
            double el = ElevationAt(sat, obs, t);

            // rising edge: horizon crossing upward → AOS somewhere in (prevT, t]
            if (prevEl <= 0.0 && el > 0.0)
            {
                DateTime aos = RefineCrossing(sat, obs, prevT, t, rising: true);

                // walk forward to the setting edge to bound the pass
                DateTime scan = aos;
                double scanEl = ElevationAt(sat, obs, scan);
                DateTime scanPrev = scan;
                double scanPrevEl = scanEl;
                DateTime los = end;
                bool foundLos = false;
                while (scan < end)
                {
                    scanPrev = scan;
                    scanPrevEl = scanEl;
                    scan += step;
                    if (scan > end) scan = end;
                    scanEl = ElevationAt(sat, obs, scan);
                    if (scanPrevEl > 0.0 && scanEl <= 0.0)
                    {
                        los = RefineCrossing(sat, obs, scanPrev, scan, rising: false);
                        foundLos = true;
                        break;
                    }
                    if (scan == end) break;
                }

                // Only report a fully-bounded pass. If the satellite is still above the
                // horizon at the window end, the pass is incomplete — the caller should
                // widen the window — so we stop without emitting a truncated pass.
                if (!foundLos)
                    break;

                DateTime maxT = RefinePeak(sat, obs, aos, los);
                var aosLa = SatelliteObserver.ObserveAt(sat, obs, aos);
                var losLa = SatelliteObserver.ObserveAt(sat, obs, los);
                var maxLa = SatelliteObserver.ObserveAt(sat, obs, maxT);

                if (maxLa.ElevationDeg >= minMaxElevationDeg)
                {
                    passes.Add(new SatellitePass(
                        aos, aosLa.AzimuthDeg,
                        maxT, maxLa.ElevationDeg, maxLa.AzimuthDeg,
                        los, losLa.AzimuthDeg));
                }

                // continue scanning after LOS
                t = los;
                prevT = los;
                prevEl = ElevationAt(sat, obs, los);
                continue;
            }

            prevEl = el;
            prevT = t;
        }

        return passes;
    }

    private static double ElevationAt(Sgp4Propagator sat, GeodeticObserver obs, DateTime utc) =>
        SatelliteObserver.ObserveAt(sat, obs, utc).ElevationDeg;

    /// Bisection on the horizon crossing between two bracketing times.
    private static DateTime RefineCrossing(Sgp4Propagator sat, GeodeticObserver obs, DateTime lo, DateTime hi, bool rising)
    {
        for (int i = 0; i < 40 && (hi - lo) > TimeSpan.FromMilliseconds(500); i++)
        {
            DateTime mid = lo + TimeSpan.FromTicks((hi - lo).Ticks / 2);
            double el = ElevationAt(sat, obs, mid);
            bool aboveAtMid = el > 0.0;
            // rising: below at lo, above at hi. Keep the bracket straddling the crossing.
            if (rising)
            {
                if (aboveAtMid) hi = mid; else lo = mid;
            }
            else
            {
                if (aboveAtMid) lo = mid; else hi = mid;
            }
        }
        return lo + TimeSpan.FromTicks((hi - lo).Ticks / 2);
    }

    /// Golden-section search for the elevation peak between AOS and LOS.
    private static DateTime RefinePeak(Sgp4Propagator sat, GeodeticObserver obs, DateTime lo, DateTime hi)
    {
        const double gr = 0.6180339887498949;
        DateTime a = lo, b = hi;
        DateTime c = b - TimeSpan.FromTicks((long)((b - a).Ticks * gr));
        DateTime d = a + TimeSpan.FromTicks((long)((b - a).Ticks * gr));
        double fc = ElevationAt(sat, obs, c);
        double fd = ElevationAt(sat, obs, d);
        for (int i = 0; i < 60 && (b - a) > TimeSpan.FromSeconds(1); i++)
        {
            if (fc > fd)
            {
                b = d; d = c; fd = fc;
                c = b - TimeSpan.FromTicks((long)((b - a).Ticks * gr));
                fc = ElevationAt(sat, obs, c);
            }
            else
            {
                a = c; c = d; fc = fd;
                d = a + TimeSpan.FromTicks((long)((b - a).Ticks * gr));
                fd = ElevationAt(sat, obs, d);
            }
        }
        return a + TimeSpan.FromTicks((b - a).Ticks / 2);
    }
}

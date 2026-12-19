using IcomRigControl.RigModel;

namespace IcomRigControl.Services;

/// One plotted SWR measurement: when, at what frequency, the SWR, and the RF
/// power-output reading (percent of the radio's full power) it was taken at.
public sealed record SwrPoint(DateTimeOffset Time, long FrequencyHz, double Swr, double PowerPercent);

/// <summary>
/// The Tune window's record of an antenna-tuning session: every SWR reading taken
/// while the radio was putting out RF, the best (lowest) one and where it was,
/// an SWR-over-time trace (the screwdriver motor or the loop's capacitor moving),
/// and an SWR-against-frequency curve (filled by live readings at whatever
/// frequency you are on, and by the analyzer-style sweep).
///
/// PURE and thread-safe — no radio I/O — so it is unit-tested directly.
/// A reading only counts when the power-output meter shows a carrier: the radio
/// measures SWR only while transmitting, and reports 1.0 on receive.
/// </summary>
public sealed class SwrTuneSession
{
    /// Below this power-output reading (percent) the radio is not putting out
    /// enough RF for its SWR reading to mean anything.
    public const double MinCarrierPowerPercent = 0.5;

    /// Live readings at frequencies within this many Hz of each other share one
    /// point on the frequency curve (the newest wins).
    public const long FrequencyBinHz = 100;

    private readonly object _lock = new();
    private readonly List<SwrPoint> _history = new();
    private readonly SortedDictionary<long, SwrPoint> _curve = new();

    /// How much of the SWR-over-time trace is kept.
    public TimeSpan HistoryWindow { get; init; } = TimeSpan.FromSeconds(60);

    public SwrPoint? Best { get; private set; }
    public SwrPoint? Latest { get; private set; }

    /// True when a reading was taken with the radio putting out RF.
    public static bool IsMeasurement(SwrReading r) => r.PowerPercent >= MinCarrierPowerPercent;

    /// Add a live reading. Returns false (and records nothing) for a receive-time reading.
    public bool Add(SwrReading r)
    {
        if (!IsMeasurement(r)) return false;
        Record(new SwrPoint(r.Timestamp, r.FrequencyHz, r.Swr, r.PowerPercent));
        return true;
    }

    /// Add a point measured by the sweep (already known to be a carrier reading).
    /// It goes on the frequency curve and can be the best point, but not on the
    /// over-time trace, which is for watching live tuning.
    public void AddSweepPoint(SwrPoint p) => Record(p, toHistory: false);

    private void Record(SwrPoint p, bool toHistory = true)
    {
        lock (_lock)
        {
            Latest = p;
            if (toHistory)
            {
                _history.Add(p);
                var cutoff = p.Time - HistoryWindow;
                int old = _history.FindIndex(h => h.Time >= cutoff);
                if (old > 0) _history.RemoveRange(0, old);
            }
            if (p.FrequencyHz > 0)
                _curve[(long)Math.Round(p.FrequencyHz / (double)FrequencyBinHz) * FrequencyBinHz] = p;
            if (Best is null || p.Swr < Best.Swr) Best = p;
        }
    }

    /// The SWR-over-time trace, oldest first.
    public IReadOnlyList<SwrPoint> History
    {
        get { lock (_lock) return _history.ToArray(); }
    }

    /// The SWR-against-frequency curve, lowest frequency first.
    public IReadOnlyList<SwrPoint> FrequencyCurve
    {
        get { lock (_lock) return _curve.Values.ToArray(); }
    }

    /// The lowest point on the frequency curve (the antenna's resonance as far as
    /// the curve shows it), or null if the curve is empty.
    public SwrPoint? CurveMinimum
    {
        get
        {
            lock (_lock)
            {
                SwrPoint? min = null;
                foreach (var p in _curve.Values)
                    if (min is null || p.Swr < min.Swr) min = p;
                return min;
            }
        }
    }

    /// Forget everything (the Reset button).
    public void Reset()
    {
        lock (_lock)
        {
            _history.Clear();
            _curve.Clear();
            Best = null;
            Latest = null;
        }
    }

    /// Clear only the frequency curve (a new sweep starts from an empty graph).
    public void ClearFrequencyCurve()
    {
        lock (_lock) _curve.Clear();
    }
}

/// <summary>
/// The tuning tone: a short beep whose pitch rises as SWR falls, so you can tune
/// by ear. Pitch breakpoints (SWR → Hz): 1.0 → 1000, 1.5 → 800, 2.0 → 650,
/// 3.0 → 450, 6.0 and above → 250. Most of the pitch range is spent below 3:1,
/// where the tuning happens. PURE (tested); the window plays the samples through
/// the computer's default speaker output — never the radio.
/// </summary>
public static class SwrTone
{
    private static readonly (double Swr, double Hz)[] Points =
    {
        (1.0, 1000), (1.5, 800), (2.0, 650), (3.0, 450), (6.0, 250),
    };

    public static double PitchHz(double swr)
    {
        if (double.IsNaN(swr) || swr <= Points[0].Swr) return Points[0].Hz;
        for (int i = 0; i < Points.Length - 1; i++)
        {
            var (s0, h0) = Points[i];
            var (s1, h1) = Points[i + 1];
            if (swr <= s1) return h0 + (swr - s0) / (s1 - s0) * (h1 - h0);
        }
        return Points[^1].Hz;
    }

    /// A sine beep with 5 ms raised-cosine fades (no clicks).
    public static float[] Beep(double hz, int milliseconds, int sampleRateHz, float amplitude = 0.3f)
    {
        int n = Math.Max(1, sampleRateHz * milliseconds / 1000);
        int ramp = Math.Min(n / 2, sampleRateHz * 5 / 1000);
        var samples = new float[n];
        for (int i = 0; i < n; i++)
        {
            double env = 1.0;
            if (ramp > 0 && i < ramp) env = 0.5 - 0.5 * Math.Cos(Math.PI * i / ramp);
            else if (ramp > 0 && i >= n - ramp) env = 0.5 - 0.5 * Math.Cos(Math.PI * (n - 1 - i) / ramp);
            samples[i] = (float)(amplitude * env * Math.Sin(2 * Math.PI * hz * i / sampleRateHz));
        }
        return samples;
    }
}

/// An analyzer-style sweep: the band it is in and the frequencies it will key on.
public sealed record SwrSweepPlan(Band Band, IReadOnlyList<long> FrequenciesHz);

/// <summary>
/// Where the tune carrier and the sweep may transmit, and how a sweep is laid out.
/// Limits: inside a ham band the radio covers (US allocations, <see cref="BandPlan"/>),
/// at least <see cref="EdgeMarginHz"/> in from either edge, never on 60 m (channelized),
/// <see cref="MinSteps"/>–<see cref="MaxSteps"/> steps no closer than <see cref="MinStepHz"/>.
/// It does NOT know your license class or the band's mode sub-bands — that stays the
/// operator's responsibility, as with the radio's own TUNE button. PURE (tested).
/// </summary>
public static class SwrSweepPlanner
{
    public const int MinSteps = 3;
    public const int MaxSteps = 41;
    public const int DefaultSteps = 21;
    public const long EdgeMarginHz = 5_000;
    public const long MinStepHz = 500;

    /// The band a carrier on this frequency would be in, or null if transmitting
    /// there is not allowed by these limits.
    public static Band? TransmitBandFor(RadioModel model, long hz)
    {
        foreach (var b in BandPlan.ForModel(model))
        {
            if (b.Label == "60m") continue;
            if (hz >= b.LowHz + EdgeMarginHz && hz <= b.HighHz - EdgeMarginHz) return b;
        }
        return null;
    }

    /// A sensible starting range: ±halfWidth around the current frequency, kept
    /// inside the band's limits. Null if the current frequency is not transmittable.
    public static (long StartHz, long StopHz)? DefaultRange(RadioModel model, long currentHz, long halfWidthHz = 50_000)
    {
        var band = TransmitBandFor(model, currentHz);
        if (band is null) return null;
        long lo = band.LowHz + EdgeMarginHz, hi = band.HighHz - EdgeMarginHz;
        return (Math.Max(lo, currentHz - halfWidthHz), Math.Min(hi, currentHz + halfWidthHz));
    }

    public static (SwrSweepPlan? Plan, string? Error) Plan(RadioModel model, long startHz, long stopHz, int steps)
    {
        if (steps < MinSteps || steps > MaxSteps)
            return (null, $"Use between {MinSteps} and {MaxSteps} steps.");
        if (stopHz <= startHz)
            return (null, "The stop frequency must be above the start frequency.");
        var band = TransmitBandFor(model, startHz);
        if (band is null)
            return (null, "The start frequency is outside the ham bands this sweep may use (or on 60 m, or too close to a band edge).");
        if (stopHz > band.HighHz - EdgeMarginHz)
            return (null, $"The stop frequency must stay inside the {band.Label} band, at least {EdgeMarginHz / 1000} kHz from its edge.");
        if ((stopHz - startHz) / (steps - 1) < MinStepHz)
            return (null, $"The steps would be closer than {MinStepHz} Hz. Use fewer steps or a wider range.");

        var freqs = new long[steps];
        for (int i = 0; i < steps; i++)
            freqs[i] = startHz + (long)Math.Round((stopHz - startHz) * (double)i / (steps - 1));
        return (new SwrSweepPlan(band, freqs), null);
    }
}

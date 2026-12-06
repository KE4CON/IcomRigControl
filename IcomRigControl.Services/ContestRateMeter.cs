namespace IcomRigControl.Services;

/// <summary>
/// A point-in-time snapshot of contest QSO rate, all derived purely from the
/// logged QSOs' UTC timestamps. Rates are in QSOs-per-hour.
/// </summary>
/// <param name="TotalQsos">Total QSOs in the log.</param>
/// <param name="Last10MinQsos">QSOs in the trailing 10 minutes.</param>
/// <param name="Last10MinRatePerHour">The trailing-10-minute pace, extrapolated to an hour (count × 6).</param>
/// <param name="Last60MinQsos">QSOs in the trailing 60 minutes (this count IS the last-hour rate).</param>
/// <param name="OverallRatePerHour">Average pace from the first QSO to now.</param>
/// <param name="BestHourQsos">The most QSOs in any 60-minute sliding window.</param>
/// <param name="FirstQsoUtc">Time of the earliest QSO, or null if the log is empty.</param>
/// <param name="LastQsoUtc">Time of the latest QSO, or null if the log is empty.</param>
public record ContestRate(
    int TotalQsos,
    int Last10MinQsos,
    double Last10MinRatePerHour,
    int Last60MinQsos,
    double OverallRatePerHour,
    int BestHourQsos,
    DateTime? FirstQsoUtc,
    DateTime? LastQsoUtc
);

/// <summary>
/// Computes a running contest rate from the logged QSOs — the "how fast am I going
/// right now?" numbers every contester watches. Pure and deterministic: it reads
/// only the QSOs' <see cref="QsoRecord.DateTimeUtc"/> values and the supplied "now",
/// so it is fully unit-testable and never touches the radio, the clock, or disk.
/// </summary>
public static class ContestRateMeter
{
    /// <summary>
    /// Snapshot the rate as of <paramref name="nowUtc"/>. QSOs timestamped after
    /// <paramref name="nowUtc"/> (e.g. a clock skew) are ignored for the trailing
    /// windows but still counted in the total. An empty log returns all zeros.
    /// </summary>
    public static ContestRate Compute(IEnumerable<QsoRecord> qsos, DateTime nowUtc)
    {
        // Snapshot the timestamps once, oldest-first, so repeated passes are cheap
        // and consistent regardless of the order the log hands them to us.
        var times = qsos.Select(q => q.DateTimeUtc).OrderBy(t => t).ToList();
        int total = times.Count;
        if (total == 0)
            return new ContestRate(0, 0, 0, 0, 0, 0, null, null);

        DateTime first = times[0];
        DateTime last = times[^1];

        DateTime tenMinAgo = nowUtc.AddMinutes(-10);
        DateTime hourAgo = nowUtc.AddHours(-1);

        int last10 = times.Count(t => t > tenMinAgo && t <= nowUtc);
        int last60 = times.Count(t => t > hourAgo && t <= nowUtc);

        // Overall pace from the first QSO to now. Guard the divisor so a single QSO
        // (or a burst within a few seconds) can't divide by ~zero and report a wild
        // rate; below a one-minute floor we just report the raw count as the rate.
        double elapsedHours = (nowUtc - first).TotalHours;
        double overall = elapsedHours >= (1.0 / 60.0) ? total / elapsedHours : total;

        int bestHour = BestSlidingHour(times);

        return new ContestRate(
            TotalQsos: total,
            Last10MinQsos: last10,
            Last10MinRatePerHour: last10 * 6.0,
            Last60MinQsos: last60,
            OverallRatePerHour: overall,
            BestHourQsos: bestHour,
            FirstQsoUtc: first,
            LastQsoUtc: last);
    }

    /// <summary>
    /// The most QSOs found in any 60-minute window. Each QSO anchors a window
    /// [t, t+60min); the window starting at some QSO always holds at least as many
    /// as any window between QSOs, so checking only QSO-anchored windows finds the
    /// true maximum. Input must be sorted oldest-first.
    /// </summary>
    private static int BestSlidingHour(List<DateTime> sortedTimes)
    {
        int best = 0;
        for (int i = 0; i < sortedTimes.Count; i++)
        {
            DateTime windowEnd = sortedTimes[i].AddHours(1);
            int count = 0;
            for (int j = i; j < sortedTimes.Count && sortedTimes[j] < windowEnd; j++)
                count++;
            if (count > best) best = count;
        }
        return best;
    }
}

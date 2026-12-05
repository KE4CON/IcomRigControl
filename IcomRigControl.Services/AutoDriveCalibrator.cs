using IcomRigControl.RigModel;

namespace IcomRigControl.Services;

/// <summary>
/// Auto-drive / ALC calibration for the in-app digital modes.
///
/// IMPORTANT (standing never-guess note): ALC is a READ-ONLY meter (CI-V 15 13). You do NOT
/// "set the ALC". What this does is find the largest TX-audio DRIVE gain at which the radio's
/// measured ALC still sits at the digital target — near zero, just flickering. More ALC than
/// that on a digital mode means the audio is overdriving the transmitter (flat-topping →
/// splatter). The "drive knob" is our own generated TX-audio amplitude (see
/// <see cref="AudioTransmitter.Gain"/>); this needs no radio-menu write.
///
/// The search is a hardware-free binary search over the gain range [minGain, 1.0]. The one
/// hardware-specific step — "transmit a steady tone at gain g and report the peak ALC" — is
/// injected as a delegate, so the search itself is deterministic and unit-testable. The real
/// probe (<see cref="CreateToneAlcProbe"/>) keys the radio through <see cref="AudioTransmitter"/>
/// (which honors TransmitInhibited and the SWR guard) and reads <see cref="Transceiver.AlcLevel"/>
/// off the live meter poll. Because it keys the transmitter, the UI must warn the operator and
/// is best run into a dummy load.
/// </summary>
public sealed class AutoDriveCalibrator
{
    public enum CalibrationStatus
    {
        /// Found a drive gain whose ALC is within the target band.
        Converged,
        /// Even at the minimum gain the ALC stays above target — the audio path is too hot
        /// (lower the radio's USB MOD / mic input level). Returns the minimum-gain result.
        FloorReached,
        /// The probe could not key the radio (TransmitInhibited, or PTT refused) — nothing measured.
        Inhibited,
        /// Cancelled before converging.
        Aborted,
    }

    public readonly record struct CalibrationResult(
        double Gain, double MeasuredAlc, CalibrationStatus Status, int Iterations);

    /// <summary>
    /// Binary-search the TX-drive gain for the highest value whose measured ALC is at the
    /// target (clean) level. <paramref name="measureAlcAtGain"/> transmits a calibration tone at
    /// the given gain (0-1) and returns the PEAK ALC observed (0-1), or a negative value if it
    /// could not transmit (TX inhibited).
    /// </summary>
    /// <param name="targetAlc">The ALC level to aim for — "just flickering". Default 0.05.</param>
    /// <param name="tolerance">Half-width of the acceptable band around the target. A gain whose
    /// ALC is ≤ target+tolerance is considered safe; one also ≥ target-tolerance is in-band and
    /// ends the search. Default 0.03.</param>
    /// <param name="maxIterations">Cap on probe transmissions (each keys the radio). Default 8.</param>
    /// <param name="minGain">The lowest drive gain the search will try. Default 0.03.</param>
    public static async Task<CalibrationResult> SearchAsync(
        Func<double, Task<double>> measureAlcAtGain,
        double targetAlc = 0.05,
        double tolerance = 0.03,
        int maxIterations = 8,
        double minGain = 0.03,
        CancellationToken ct = default)
    {
        if (measureAlcAtGain is null) throw new ArgumentNullException(nameof(measureAlcAtGain));

        double safeCeiling = targetAlc + tolerance; // ALC at/below this is safe (not overdriving)
        double inBandFloor = targetAlc - tolerance;  // ALC at/above this means we're using enough drive
        int iterations = 0;

        // 1. Probe full drive first. If ALC is already safe at gain 1.0 there is nothing to reduce
        //    (a quiet audio path, or the radio's own input level already tamed it).
        double alcAtFull = await measureAlcAtGain(1.0);
        iterations++;
        if (ct.IsCancellationRequested) return new CalibrationResult(1.0, alcAtFull, CalibrationStatus.Aborted, iterations);
        if (alcAtFull < 0) return new CalibrationResult(1.0, alcAtFull, CalibrationStatus.Inhibited, iterations);
        if (alcAtFull <= safeCeiling)
            return new CalibrationResult(1.0, alcAtFull, CalibrationStatus.Converged, iterations);

        // 2. Probe the floor. If even minimum drive is still too hot, the operator must lower the
        //    radio's input level; report the floor result rather than a false "clean" gain.
        double alcAtFloor = await measureAlcAtGain(minGain);
        iterations++;
        if (ct.IsCancellationRequested) return new CalibrationResult(minGain, alcAtFloor, CalibrationStatus.Aborted, iterations);
        if (alcAtFloor < 0) return new CalibrationResult(minGain, alcAtFloor, CalibrationStatus.Inhibited, iterations);
        if (alcAtFloor > safeCeiling)
            return new CalibrationResult(minGain, alcAtFloor, CalibrationStatus.FloorReached, iterations);

        // 3. Binary search between the (hot) full drive and the (safe) floor for the largest gain
        //    that is still safe. ALC rises monotonically with drive, so the invariant holds:
        //    lo is always safe, hi is always too hot.
        double lo = minGain, hi = 1.0;
        double bestGain = minGain, bestAlc = alcAtFloor;

        while (iterations < maxIterations && (hi - lo) > 0.01)
        {
            ct.ThrowIfCancellationRequested();
            double mid = (lo + hi) / 2.0;
            double alc = await measureAlcAtGain(mid);
            iterations++;
            if (alc < 0) return new CalibrationResult(bestGain, bestAlc, CalibrationStatus.Inhibited, iterations);

            if (alc > safeCeiling)
            {
                hi = mid; // too hot — must reduce
            }
            else
            {
                lo = mid; // safe — remember it and try to push drive higher
                bestGain = mid;
                bestAlc = alc;
                if (alc >= inBandFloor)
                    return new CalibrationResult(bestGain, bestAlc, CalibrationStatus.Converged, iterations); // in band
            }
        }

        return new CalibrationResult(bestGain, bestAlc, CalibrationStatus.Converged, iterations);
    }

    /// <summary>
    /// Generate a steady single-tone calibration signal: a <paramref name="freqHz"/> sine of
    /// <paramref name="seconds"/> at <paramref name="sampleRateHz"/>, full-scale by default. The
    /// drive gain is applied by <see cref="AudioTransmitter"/>, so leave the amplitude at 1.0 and
    /// vary the transmitter's Gain during the search.
    /// </summary>
    public static float[] GenerateTone(double freqHz, double seconds, int sampleRateHz, double amplitude = 1.0)
    {
        int n = (int)(seconds * sampleRateHz);
        if (n < 0) n = 0;
        var tone = new float[n];
        double step = 2.0 * Math.PI * freqHz / sampleRateHz;
        for (int i = 0; i < n; i++)
            tone[i] = (float)(amplitude * Math.Sin(step * i));
        return tone;
    }

    /// <summary>
    /// Build the real "transmit a tone at gain g and report peak ALC" probe for
    /// <see cref="SearchAsync"/>. It sets the transmitter's drive <see cref="AudioTransmitter.Gain"/>
    /// to the candidate, keys + plays a steady tone (returning -1 if the radio refused to key, i.e.
    /// TransmitInhibited), and samples <see cref="Transceiver.AlcLevel"/> from the live meter poll
    /// for the duration, returning the peak seen. The transmitter's Gain is left at the last
    /// candidate; the caller applies the final calibrated gain (and persists it) when done.
    /// </summary>
    public static Func<double, Task<double>> CreateToneAlcProbe(
        Transceiver transceiver,
        AudioTransmitter transmitter,
        int sampleRateHz = 48000,
        double toneHz = 1500,
        double toneSeconds = 1.2,
        string? audioDeviceName = null)
    {
        float[] tone = GenerateTone(toneHz, toneSeconds, sampleRateHz);

        return async gain =>
        {
            // TransmitInhibited makes AudioTransmitter no-op the PTT but still return true (it plays
            // the audio with the radio un-keyed). A non-transmitting radio reads ~0 ALC, which would
            // look like a false "clean at full drive". So refuse up front rather than mis-measure.
            if (transceiver.TransmitInhibited) return -1;

            transmitter.Gain = gain;

            double peak = 0;
            void OnMeter(object? _, MeterSnapshot s) { if (s.AlcLevel > peak) peak = s.AlcLevel; }
            transceiver.MeterUpdated += OnMeter;
            try
            {
                bool played = await transmitter.TransmitAsync(tone, sampleRateHz, audioDeviceName);
                if (!played) return -1; // another transmission already in flight — nothing measured
            }
            finally
            {
                transceiver.MeterUpdated -= OnMeter;
            }
            return peak;
        };
    }
}

namespace IcomRigControl.CivEngine;

/// <summary>
/// Peak-hold accumulator for a spectrum trace. Each sweep is a set of per-bin levels
/// (0..255, the same scale the waterfall uses); the peak line holds the highest level
/// each bin has reached and then sags slowly by <see cref="DecayPerSweep"/> each sweep,
/// so a brief signal leaves a mark that fades gradually instead of vanishing. Classic
/// panadapter "max hold". Pure and stateful — no UI, no I/O — so it is unit-testable; the
/// drawing control owns one of these.
/// </summary>
public sealed class SpectrumTrace
{
    private int[] _peak = System.Array.Empty<int>();

    /// <summary>How many levels (0..255) the peak line sags per sweep. 0 = never decays.</summary>
    public int DecayPerSweep { get; set; } = 2;

    /// <summary>The current peak-hold levels, one per bin (empty until the first sweep).</summary>
    public IReadOnlyList<int> Peak => _peak;

    /// <summary>
    /// Fold one sweep into the peak line: each bin becomes the greater of the decayed
    /// previous peak and this sweep's level. Resizes (and resets) if the bin count changes.
    /// </summary>
    public void Push(int[] sweep)
    {
        if (sweep.Length == 0) return;
        if (_peak.Length != sweep.Length) _peak = new int[sweep.Length];

        for (int i = 0; i < sweep.Length; i++)
        {
            int decayed = System.Math.Max(0, _peak[i] - DecayPerSweep);
            _peak[i] = System.Math.Max(decayed, sweep[i]);
        }
    }

    /// <summary>Clear the peak line back to zero.</summary>
    public void Reset() => System.Array.Clear(_peak, 0, _peak.Length);
}

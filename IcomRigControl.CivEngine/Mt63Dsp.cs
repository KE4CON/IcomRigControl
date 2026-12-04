namespace IcomRigControl.CivEngine;

/// <summary>
/// The fast Walsh–Hadamard transform pair used by the MT63 modem's forward-error-correction
/// layer. MT63 spreads each character across all 64 carriers with the inverse Walsh transform
/// (so one character's energy is smeared over the whole spectrum and survives a few lost
/// carriers), and recovers it with the forward transform.
///
/// SOURCE (standing "never guess a technical value" rule): these are transcribed verbatim from
/// Pawel Jałocha SP9VRC's MT63 code as carried in fldigi (src/mt63/dsp.cxx, dspWalshTrans /
/// dspWalshInvTrans). Note the specific, non-obvious sign convention — the forward transform
/// computes (bit2 - bit1) in its second output, the inverse (bit1 - bit2) — which MUST be kept
/// exactly or MT63 from other software/radios will not decode. Do NOT "tidy" these into the
/// textbook symmetric butterfly. See CLAUDE.md MT63.
/// </summary>
public static class Mt63Dsp
{
    /// Forward Walsh–Hadamard transform in place. Len must be a power of two.
    public static void WalshTrans(double[] data, int len)
    {
        for (int step = 1; step < len; step *= 2)
            for (int ptr = 0; ptr < len; ptr += 2 * step)
                for (int p = ptr; p - ptr < step; p++)
                {
                    double bit1 = data[p];
                    double bit2 = data[p + step];
                    data[p] = bit1 + bit2;
                    data[p + step] = bit2 - bit1;
                }
    }

    /// Inverse Walsh–Hadamard transform in place. Len must be a power of two.
    public static void WalshInvTrans(double[] data, int len)
    {
        for (int step = len / 2; step > 0; step /= 2)
            for (int ptr = 0; ptr < len; ptr += 2 * step)
                for (int p = ptr; p - ptr < step; p++)
                {
                    double bit1 = data[p];
                    double bit2 = data[p + step];
                    data[p] = bit1 - bit2;
                    data[p + step] = bit1 + bit2;
                }
    }
}

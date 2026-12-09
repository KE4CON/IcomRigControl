using System;
using System.Collections.Generic;

namespace IcomRigControl.CivEngine;

/// <summary>A decoded WSPR spot: the message plus where/when it was found.</summary>
public sealed record WsprDecode(
    WsprMessage Message,
    double BaseFrequencyHz,  // audio frequency of tone 0 (= profile base + measured offset)
    double DtSeconds,        // time offset of the transmission start within the captured audio
    int SymbolErrors,        // raw channel-symbol errors vs. the re-encoded message (0 = perfect)
    double SnrDb);           // rough SNR estimate (dB, ~2500 Hz reference) — approximate

/// <summary>
/// Decodes WSPR off the radio's USB audio: the full receive chain that mirrors
/// <see cref="WsprModulator"/> + <see cref="WsprEncoder"/> in reverse. Steps:
///   1. Sync search — slide the known 162-bit pr3 sync vector across time (dt) and audio frequency
///      (df) and keep the (dt, df) that best correlates with which symbols should sit on the even
///      vs. odd tone pair. Coarse grid, then a fine refine around the peak.
///   2. 4-FSK soft demod — at the locked (dt, df), measure the four tone powers per symbol with a
///      Goertzel; the known sync bit says which tone pair carries code bit 0 vs. 1, giving a soft
///      0-255 confidence per code bit.
///   3. De-interleave (inverse of the encoder's bit-reversal permutation) → encoder order.
///   4. Fano-decode (<see cref="WsprFanoDecoder"/>) → message bytes → <see cref="WsprMessageUnpack"/>.
///   5. Re-encode the decoded message and count channel-symbol disagreements as a confidence gate,
///      so pure noise does not produce a false spot (WSPR carries no CRC).
///
/// Performance note: the sync search runs a direct Goertzel at the native sample rate, so a full
/// real-band search is heavy (it runs once per 2-minute window). Decimating to ~375 Hz baseband
/// (the wsprd approach) is the planned speed-up — deliberately deferred until real off-air WSPR
/// has been confirmed, so the decoder core is validated before its DSP is optimized (same
/// first-validate-then-optimize discipline as the HF-APRS DPLL). See CLAUDE.md WSPR.
/// </summary>
public static class WsprReceiver
{
    /// <summary>
    /// The de-interleave permutation: encoder-order index for each air-order index. Built once from
    /// the same 8-bit bit-reversal walk the encoder interleaves with (so it is guaranteed to invert
    /// it). <c>SrcForAir[j]</c> = the encoder-order position whose code bit the air carries at j.
    /// </summary>
    private static readonly int[] SrcForAir = BuildDeinterleaveMap();

    private static int[] BuildDeinterleaveMap()
    {
        var srcForAir = new int[WsprProfile.SymbolCount];
        int p = 0, i = 0;
        while (p < WsprProfile.SymbolCount)
        {
            int j = BitReverse8(i);
            if (j < WsprProfile.SymbolCount)
            {
                srcForAir[j] = p; // encoder wrote src[p] into air position j
                p++;
            }
            i++;
        }
        return srcForAir;
    }

    private static int BitReverse8(int v)
    {
        int r = 0;
        for (int b = 0; b < 8; b++) { r = (r << 1) | (v & 1); v >>= 1; }
        return r;
    }

    /// <summary>De-interleave 162 air-order soft values into encoder order.</summary>
    public static byte[] Deinterleave(byte[] air)
    {
        if (air is null) throw new ArgumentNullException(nameof(air));
        if (air.Length != WsprProfile.SymbolCount)
            throw new ArgumentException($"Expected {WsprProfile.SymbolCount} values.", nameof(air));
        var outp = new byte[WsprProfile.SymbolCount];
        for (int j = 0; j < WsprProfile.SymbolCount; j++)
            outp[SrcForAir[j]] = air[j];
        return outp;
    }

    /// <summary>
    /// Try to decode one WSPR transmission from a captured audio buffer. The buffer must hold at
    /// least one full transmission (≈110.6 s). Returns null if nothing decodes.
    /// </summary>
    /// <param name="audio">Mono audio samples.</param>
    /// <param name="sampleRate">Sample rate (Hz).</param>
    /// <param name="profile">WSPR profile (base tone).</param>
    /// <param name="freqSearchHz">± audio-frequency search range around the base tone.</param>
    /// <param name="dtSearchSeconds">Latest start offset to search for (0..this).</param>
    public static WsprDecode? Decode(float[] audio, int sampleRate, WsprProfile? profile = null,
        double freqSearchHz = 110.0, double dtSearchSeconds = 2.0)
    {
        if (audio is null) throw new ArgumentNullException(nameof(audio));
        profile ??= WsprProfile.Default;
        int spp = (int)Math.Round(sampleRate * WsprProfile.SymbolSeconds);
        long need = (long)spp * WsprProfile.SymbolCount;
        if (audio.Length < need) return null;

        int maxDtSamples = (int)Math.Min(Math.Round(dtSearchSeconds * sampleRate), audio.Length - need);
        if (maxDtSamples < 0) maxDtSamples = 0;

        // Coarse search: dt in half-symbol steps, df in tone-spacing steps.
        double bestMetric = double.NegativeInfinity;
        int bestDt = 0;
        double bestDf = 0.0;
        int dtStep = Math.Max(1, spp / 2);
        double dfStep = WsprProfile.ToneSpacingHz;
        for (int dt = 0; dt <= maxDtSamples; dt += dtStep)
        {
            for (double df = -freqSearchHz; df <= freqSearchHz; df += dfStep)
            {
                double mcs = SyncMetric(audio, dt, df, spp, sampleRate, profile);
                if (mcs > bestMetric) { bestMetric = mcs; bestDt = dt; bestDf = df; }
            }
        }

        // Fine search around the coarse peak.
        int fineDtLo = Math.Max(0, bestDt - spp / 2);
        int fineDtHi = Math.Min(maxDtSamples, bestDt + spp / 2);
        int fineDtStep = Math.Max(1, spp / 8);
        double fineDfStep = WsprProfile.ToneSpacingHz / 8.0;
        for (int dt = fineDtLo; dt <= fineDtHi; dt += fineDtStep)
        {
            for (double df = bestDf - WsprProfile.ToneSpacingHz; df <= bestDf + WsprProfile.ToneSpacingHz; df += fineDfStep)
            {
                double mcs = SyncMetric(audio, dt, df, spp, sampleRate, profile);
                if (mcs > bestMetric) { bestMetric = mcs; bestDt = dt; bestDf = df; }
            }
        }

        // Soft demod at the locked (dt, df).
        var air = new byte[WsprProfile.SymbolCount];
        var hardTones = new byte[WsprProfile.SymbolCount];
        double sigPow = 0, noisePow = 0;
        var p = new double[4];
        for (int ci = 0; ci < WsprProfile.SymbolCount; ci++)
        {
            int start = bestDt + ci * spp;
            TonePowers(audio, start, spp, bestDf, sampleRate, profile, p);

            int sync = WsprEncoder.Sync[ci];     // known per-symbol sync bit
            double p0 = p[sync];                 // code bit 0 ⇒ tone == sync
            double p1 = p[sync + 2];             // code bit 1 ⇒ tone == sync + 2
            double d = (p1 - p0) / (p1 + p0 + 1e-9);
            int s = (int)Math.Round(127.5 + 127.5 * d);
            air[ci] = (byte)Math.Clamp(s, 0, 255);

            // Hard tone (loudest of 4) for the confidence gate and SNR.
            int best = 0; double bestP = p[0];
            for (int tn = 1; tn < 4; tn++) if (p[tn] > bestP) { bestP = p[tn]; best = tn; }
            hardTones[ci] = (byte)best;
            sigPow += bestP;
            noisePow += (p[0] + p[1] + p[2] + p[3] - bestP) / 3.0;
        }

        byte[] code = Deinterleave(air);
        if (!WsprFanoDecoder.Decode(code, out byte[] data, out _)) return null;

        WsprMessage? msg = WsprMessageUnpack.Unpack(data);
        if (msg is null) return null;

        // Confidence gate: re-encode and count channel-symbol disagreements.
        int symErrors;
        try
        {
            byte[] re = WsprEncoder.Encode(msg.Callsign, msg.Grid, msg.PowerDbm);
            symErrors = 0;
            for (int ci = 0; ci < WsprProfile.SymbolCount; ci++)
                if (re[ci] != hardTones[ci]) symErrors++;
        }
        catch
        {
            return null; // decoded message is not re-encodable ⇒ not a real plain message
        }
        // Over half the symbols wrong ⇒ almost certainly a noise false-decode (no CRC in WSPR).
        if (symErrors > WsprProfile.SymbolCount / 2) return null;

        double snr = EstimateSnrDb(sigPow, noisePow);
        double baseFreq = profile.BaseToneHz + bestDf;
        double dtSec = bestDt / (double)sampleRate;
        return new WsprDecode(msg, baseFreq, dtSec, symErrors, snr);
    }

    /// <summary>
    /// Sync correlation for a candidate (dt, df): how strongly the symbols that the pr3 vector says
    /// should sit on the odd tone pair actually carry more odd-tone than even-tone power, summed
    /// over all 162 symbols. Larger = better alignment.
    /// </summary>
    private static double SyncMetric(float[] audio, int dtSamples, double dfHz, int spp,
        int sampleRate, WsprProfile profile)
    {
        var p = new double[4];
        double metric = 0.0;
        for (int ci = 0; ci < WsprProfile.SymbolCount; ci++)
        {
            int start = dtSamples + ci * spp;
            TonePowers(audio, start, spp, dfHz, sampleRate, profile, p);
            double even = p[0] + p[2];
            double odd = p[1] + p[3];
            metric += WsprEncoder.Sync[ci] == 1 ? (odd - even) : (even - odd);
        }
        return metric;
    }

    /// <summary>Goertzel power of each of the four FSK tones over one symbol window.</summary>
    private static void TonePowers(float[] audio, int start, int count, double dfHz,
        int sampleRate, WsprProfile profile, double[] p)
    {
        for (int tn = 0; tn < 4; tn++)
        {
            double f = profile.BaseToneHz + dfHz + tn * WsprProfile.ToneSpacingHz;
            p[tn] = Goertzel(audio, start, count, f, sampleRate);
        }
    }

    private static double Goertzel(float[] x, int start, int count, double freq, int sampleRate)
    {
        if (start < 0 || start + count > x.Length) return 0.0;
        double w = 2.0 * Math.PI * freq / sampleRate;
        double coeff = 2.0 * Math.Cos(w);
        double s1 = 0, s2 = 0;
        for (int n = 0; n < count; n++)
        {
            double s0 = x[start + n] + coeff * s1 - s2;
            s2 = s1; s1 = s0;
        }
        double power = s1 * s1 + s2 * s2 - coeff * s1 * s2;
        return power > 0 ? power : 0.0;
    }

    private static double EstimateSnrDb(double sigPow, double noisePow)
    {
        if (noisePow <= 0) return 0.0;
        double ratio = (sigPow - noisePow) / noisePow;
        if (ratio <= 0) return -40.0;
        // ~ convert the per-symbol (~1.46 Hz) measurement toward the WSPR 2500 Hz reference band.
        double snr = 10.0 * Math.Log10(ratio) - 32.0;
        return Math.Clamp(snr, -40.0, 40.0);
    }
}

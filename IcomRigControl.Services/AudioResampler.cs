namespace IcomRigControl.Services;

/// <summary>
/// A tiny pure-managed linear resampler for mono float audio. The Band DVR stores
/// per-QSO clips at 11.025 kHz, but the Whisper transcription engine only accepts
/// 16 kHz WAV, so clips are resampled before transcription. Linear interpolation is
/// plenty for speech-to-text (whisper does its own feature extraction); this just
/// gets the sample rate right. Pure and deterministic, so it is unit-testable with no
/// audio library — works on Windows, macOS, Linux, and the Pi. See CLAUDE.md
/// per-QSO transcription.
/// </summary>
public static class AudioResampler
{
    /// <summary>
    /// Resamples <paramref name="samples"/> from <paramref name="srcRateHz"/> to
    /// <paramref name="dstRateHz"/> by linear interpolation. Returns the input
    /// unchanged (a copy) when the rates match or the input is empty. Rates must be
    /// positive.
    /// </summary>
    public static float[] Resample(float[] samples, int srcRateHz, int dstRateHz)
    {
        ArgumentNullException.ThrowIfNull(samples);
        if (srcRateHz <= 0) throw new ArgumentOutOfRangeException(nameof(srcRateHz));
        if (dstRateHz <= 0) throw new ArgumentOutOfRangeException(nameof(dstRateHz));

        if (srcRateHz == dstRateHz || samples.Length == 0)
            return (float[])samples.Clone();

        // One output sample every (src/dst) input samples. Length rounds to the
        // nearest whole sample so a round-trip returns ~the same duration.
        long outLen = (long)Math.Round(samples.Length * (double)dstRateHz / srcRateHz);
        if (outLen <= 0) return Array.Empty<float>();

        var outp = new float[outLen];
        double step = (double)srcRateHz / dstRateHz; // input samples per output sample
        for (long i = 0; i < outLen; i++)
        {
            double srcPos = i * step;
            int i0 = (int)srcPos;
            if (i0 >= samples.Length - 1)
            {
                outp[i] = samples[^1]; // clamp at the tail
                continue;
            }
            double frac = srcPos - i0;
            outp[i] = (float)(samples[i0] * (1.0 - frac) + samples[i0 + 1] * frac);
        }
        return outp;
    }
}

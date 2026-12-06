using System;
using System.Collections.Generic;

namespace IcomRigControl.CivEngine;

/// <summary>
/// Generates on/off-keyed CW practice audio with FARNSWORTH timing: the dits and dahs
/// (and the gaps inside a character) are keyed at a fast <c>characterWpm</c>, while the
/// gaps BETWEEN characters and words are stretched so the overall copy rate is a slower
/// <c>effectiveWpm</c>. This is how CW is taught (LICW / Koch / ARRL): you hear each
/// letter at its real, fast rhythm from the start, but get extra thinking time between
/// letters. When effectiveWpm &gt;= characterWpm it degenerates to standard timing.
///
/// TIMING GROUNDED (never-guess) on the ARRL standard, Jon Bloom KE3Z, "A Standard for
/// Morse Timing Using the Farnsworth Technique" (QEX, 1990): the PARIS word is 50 units,
/// of which 31 units are the character portion (dits/dahs + intra-character gaps) and 19
/// are spacing (four 3-unit inter-letter gaps + one 7-unit word gap). At character speed
/// c the character portion takes 31 * (1.2/c) = 37.2/c seconds; the whole word must take
/// 60/s seconds at effective speed s; so the 19 spacing units share (60/s - 37.2/c)
/// seconds, giving one Farnsworth spacing unit tf = (60/s - 37.2/c)/19. When s == c this
/// reduces to tf = 1.2/c = one dit, i.e. normal spacing.
///
/// VERIFIED against the published worked example c=18, s=5: dit = 1.2/18 = 66.7 ms;
/// tf = (60/5 - 37.2/18)/19 = 0.52281 s; inter-letter gap = 3*tf = 1568.4 ms; word gap =
/// 7*tf = 3659.6 ms — matching the standard's own numbers.
/// </summary>
public static class FarnsworthModulator
{
    /// <summary>
    /// The grounded Farnsworth timing, in seconds, for a character speed and effective
    /// speed: the dit length, the inter-character gap, and the inter-word gap. Pure, so the
    /// standard's numbers can be asserted directly. Effective speed is clamped to the
    /// character speed (never faster), and spacing never drops below standard timing.
    /// </summary>
    public static (double DitSec, double CharGapSec, double WordGapSec) Timing(double characterWpm, double effectiveWpm)
    {
        double c = characterWpm <= 0 ? 18 : characterWpm;
        double s = effectiveWpm <= 0 ? c : Math.Min(effectiveWpm, c);
        double ditSec = 1.2 / c;
        double tf = (60.0 / s - 37.2 / c) / 19.0;
        if (tf < ditSec) tf = ditSec;
        return (ditSec, 3 * tf, 7 * tf);
    }

    /// <summary>
    /// Builds CW audio for <paramref name="text"/>. Characters with no Morse mapping are
    /// skipped; a space is a word gap. A short raised-cosine ramp on each tone avoids clicks.
    /// </summary>
    /// <param name="text">The message to key.</param>
    /// <param name="characterWpm">Element speed (how fast each letter is sent), WPM.</param>
    /// <param name="effectiveWpm">Overall copy speed, WPM. Clamped to characterWpm if higher.</param>
    /// <param name="pitchHz">Tone frequency (CW pitch), e.g. 600 Hz.</param>
    /// <param name="sampleRateHz">Output sample rate.</param>
    /// <param name="amplitude">Peak tone amplitude (0..1).</param>
    public static float[] Modulate(string text, double characterWpm = 18, double effectiveWpm = 9,
                                   double pitchHz = 600, int sampleRateHz = 44100, double amplitude = 0.6)
    {
        double c = characterWpm <= 0 ? 18 : characterWpm;
        double s = effectiveWpm <= 0 ? c : Math.Min(effectiveWpm, c); // never faster than char speed

        double ditSec = 1.2 / c;
        // Farnsworth spacing unit; never shorter than a dit (the s==c / s>c case).
        double tf = (60.0 / s - 37.2 / c) / 19.0;
        if (tf < ditSec) tf = ditSec;

        int ditSamples = Math.Max(1, (int)Math.Round(ditSec * sampleRateHz));
        int dahSamples = 3 * ditSamples;
        int elementGap = ditSamples;                                   // intra-character gap (char speed)
        int charGap = Math.Max(1, (int)Math.Round(3 * tf * sampleRateHz)); // inter-character gap (Farnsworth)
        int wordGap = Math.Max(1, (int)Math.Round(7 * tf * sampleRateHz)); // inter-word gap (Farnsworth)
        int rampSamples = Math.Min(ditSamples / 2, Math.Max(1, (int)Math.Round(0.005 * sampleRateHz)));

        var samples = new List<float>();
        bool firstCharOfWord = true;
        bool anyCharYet = false;

        for (int pos = 0; pos < text.Length; pos++)
        {
            char raw = text[pos];
            if (raw == ' ')
            {
                if (anyCharYet) AppendSilence(samples, wordGap);
                firstCharOfWord = true;
                continue;
            }

            // A prosign token written <AR>, <SK>, … is keyed as one run-together sound.
            string? pattern;
            if (raw == '<')
            {
                int close = text.IndexOf('>', pos + 1);
                if (close < 0) break; // malformed; stop cleanly
                pattern = MorseCode.EncodeProsign(text.Substring(pos + 1, close - pos - 1));
                pos = close; // consume through '>'
            }
            else
            {
                pattern = MorseCode.Encode(raw);
            }
            if (pattern is null) continue;

            if (anyCharYet && !firstCharOfWord)
                AppendSilence(samples, charGap);

            for (int i = 0; i < pattern.Length; i++)
            {
                if (i > 0) AppendSilence(samples, elementGap);
                AppendTone(samples, pattern[i] == '-' ? dahSamples : ditSamples,
                           pitchHz, sampleRateHz, amplitude, rampSamples);
            }

            anyCharYet = true;
            firstCharOfWord = false;
        }

        return samples.ToArray();
    }

    private static void AppendTone(List<float> buf, int count, double freq, int sampleRate,
                                   double amp, int ramp)
    {
        double w = 2 * Math.PI * freq / sampleRate;
        int start = buf.Count;
        for (int i = 0; i < count; i++)
        {
            double env = 1.0;
            if (ramp > 0)
            {
                if (i < ramp) env = 0.5 * (1 - Math.Cos(Math.PI * i / ramp));             // rise
                else if (i >= count - ramp) env = 0.5 * (1 - Math.Cos(Math.PI * (count - 1 - i) / ramp)); // fall
            }
            buf.Add((float)(amp * env * Math.Sin(w * (start + i))));
        }
    }

    private static void AppendSilence(List<float> buf, int count)
    {
        for (int i = 0; i < count; i++) buf.Add(0f);
    }
}

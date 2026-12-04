using System;
using System.Collections.Generic;

namespace IcomRigControl.CivEngine;

/// <summary>
/// Generates PSK31 (differential BPSK) audio for a text string. The text becomes a
/// Varicode bit stream (each character's code + a "00" gap), the bits are
/// differentially encoded — a '0' flips the carrier phase 180 degrees, a '1' keeps it
/// — and the result is sent as a bipolar baseband (+1/-1 per symbol) shaped by a
/// raised-cosine pulse and multiplied onto the audio sub-carrier. The raised-cosine
/// shaping is what makes PSK31 narrow: when two adjacent symbols have the same phase
/// the amplitude stays flat, and at every phase reversal the amplitude glides through
/// zero instead of clicking, so there are no broadband key-clicks.
///
/// Leading and trailing idle (continuous zeros = continuous phase reversals) give the
/// receiver a steady pattern to lock its symbol clock onto. Like the CW/RTTY
/// modulators, its real job is to make the decoder testable without a radio: modulate
/// a known string, feed it back through PskDecoder, and assert it round-trips. See
/// CLAUDE.md PSK31.
/// </summary>
public static class PskModulator
{
    /// <param name="idleBits">Leading and trailing idle (zero) bits for receiver sync.</param>
    public static float[] Modulate(string text, PskProfile? profile = null, int sampleRateHz = 44100,
                                   double amplitude = 0.6, int idleBits = 32)
    {
        var p = profile ?? PskProfile.Bpsk31;
        double spb = sampleRateHz / p.BaudRate; // samples per symbol (fractional)

        // Bit stream: idle zeros, the varicode, then idle zeros.
        string bits = new string('0', idleBits) + PskVaricode.EncodeText(text) + new string('0', idleBits);

        // Differential BPSK: start at +1; a '0' bit reverses, a '1' holds.
        int n = bits.Length;
        var d = new double[n + 1];
        double prev = 1.0;
        for (int i = 0; i < n; i++)
        {
            prev = bits[i] == '0' ? -prev : prev;
            d[i] = prev;
        }
        d[n] = d[n - 1]; // trailing pulse tail reuses the last symbol

        // Render. baseband(x) = d[n0]*P(frac) + d[n0+1]*P(frac-1), with the raised-cosine
        // pulse P(u)=0.5*(1+cos(pi*u)) on |u|<1 (span of two symbols). Those two weights
        // sum to 1, so equal adjacent symbols give flat amplitude and opposite ones give
        // a cosine glide through zero at the boundary.
        int sampleCount = (int)Math.Round((n) * spb);
        var samples = new float[sampleCount];
        double w = 2 * Math.PI * p.CenterFrequencyHz / sampleRateHz;

        for (int k = 0; k < sampleCount; k++)
        {
            double x = k / spb;
            int n0 = (int)Math.Floor(x);
            double frac = x - n0;
            if (n0 >= n) { n0 = n - 1; frac = 1.0; }

            double w0 = 0.5 * (1 + Math.Cos(Math.PI * frac));       // weight of symbol n0
            double w1 = 0.5 * (1 - Math.Cos(Math.PI * frac));       // weight of symbol n0+1
            double next = (n0 + 1 <= n) ? d[n0 + 1] : d[n0];
            double baseband = d[n0] * w0 + next * w1;

            samples[k] = (float)(amplitude * baseband * Math.Cos(w * k));
        }
        return samples;
    }
}

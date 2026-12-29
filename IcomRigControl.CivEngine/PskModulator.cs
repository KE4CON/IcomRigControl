using System;
using System.Collections.Generic;
using System.Numerics;

namespace IcomRigControl.CivEngine;

/// <summary>
/// Generates PSK31 audio for a text string. The text becomes a Varicode bit stream
/// (each character's code + a "00" gap), the bits are differentially encoded, and the
/// result is sent as a (possibly complex) baseband shaped by a raised-cosine pulse and
/// mixed onto the audio sub-carrier. The raised-cosine shaping is what makes PSK31
/// narrow: when two adjacent symbols have the same phase the amplitude stays flat, and
/// at every phase change the amplitude glides smoothly instead of clicking.
///
/// BPSK (PSK31 to PSK250): a '0' bit flips the carrier phase 180 degrees, a '1' holds it —
/// so each symbol is the real value +1 or -1.
///
/// QPSK: each Varicode bit is first run through the rate-1/2 convolutional code
/// (PskConvolutionalCode), which emits one of FOUR phase shifts {0, +90, 180, -90} per
/// symbol; that shift is applied differentially to the running carrier phase, so each
/// symbol is a complex unit phasor. The decoder's Viterbi then error-corrects it.
///
/// Leading idle (continuous zeros = continuous 180-degree reversals, the same in BPSK and
/// QPSK because an all-zeros encoder window maps to 180) gives the receiver a steady
/// pattern to lock its symbol clock onto. At the end BPSK sends a steady tone, which is how
/// other programs know the message is over; QPSK sends zeros until the last letter has come
/// out of the receiver's error correction (fldigi needs 68). Like the CW/RTTY modulators,
/// its real job is to make the decoder testable without a radio: modulate a known
/// string, feed it back through PskDecoder, and assert it round-trips. See CLAUDE.md PSK31.
/// </summary>
public static class PskModulator
{
    // Unit phasor for each phase-shift quadrant (0=0, 1=+90, 2=180, 3=-90).
    private static readonly Complex[] Quadrant =
    {
        new(1, 0), new(0, 1), new(-1, 0), new(0, -1),
    };

    /// <param name="idleBits">Idle bits before and after the text. 0 = about one second, as fldigi does.</param>
    public static float[] Modulate(string text, PskProfile? profile = null, int sampleRateHz = 44100,
                                   double amplitude = 0.6, int idleBits = 0)
    {
        var p = profile ?? PskProfile.Bpsk31;
        double spb = sampleRateHz / p.BaudRate; // samples per symbol (fractional)

        if (idleBits <= 0) idleBits = (int)Math.Round(32 * p.BaudRate / 31.25);
        string bits = new string('0', idleBits) + PskVaricode.EncodeText(text)
                      + (p.Qpsk ? new string('0', Math.Max(idleBits, 72)) : new string('1', idleBits));

        // Differentially encode each bit into a complex carrier phasor.
        int n = bits.Length;
        var c = new Complex[n + 1];
        if (!p.Qpsk)
        {
            // BPSK: start at +1; a '0' reverses (180), a '1' holds. Real-valued phasors,
            // so the render below reduces to exactly the old amplitude*baseband*cos(wk).
            double prev = 1.0;
            for (int i = 0; i < n; i++)
            {
                prev = bits[i] == '0' ? -prev : prev;
                c[i] = new Complex(prev, 0);
            }
        }
        else
        {
            // QPSK: convolutional-encode each bit to a phase shift, accumulate it
            // differentially into the carrier phase.
            var enc = new PskConvolutionalCode();
            Complex cur = new(1, 0);
            for (int i = 0; i < n; i++)
            {
                int q = enc.EncodeBit(bits[i] - '0');
                cur *= Quadrant[q];
                c[i] = cur;
            }
        }
        c[n] = c[n - 1]; // trailing pulse tail reuses the last symbol

        // Render. baseband(x) = c[n0]*P(frac) + c[n0+1]*P(frac-1), with the raised-cosine
        // pulse P(u)=0.5*(1+cos(pi*u)) spanning two symbols. The two weights sum to 1, so
        // equal adjacent symbols give flat amplitude and opposite ones glide through zero.
        int sampleCount = (int)Math.Round(n * spb);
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
            Complex next = (n0 + 1 <= n) ? c[n0 + 1] : c[n0];
            Complex baseband = c[n0] * w0 + next * w1;

            // Re(baseband * e^{j w k}) = Re*cos - Im*sin. For BPSK (Im=0) this is exactly
            // the original amplitude*baseband*cos(w k), byte-for-byte.
            double carrierCos = Math.Cos(w * k);
            double carrierSin = Math.Sin(w * k);
            samples[k] = (float)(amplitude * (baseband.Real * carrierCos - baseband.Imaginary * carrierSin));
        }
        return samples;
    }
}

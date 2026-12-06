using System;

namespace IcomRigControl.CivEngine;

/// <summary>
/// Renders WSPR channel symbols to continuous-phase 4-FSK audio for transmit through the radio's
/// SSB (USB) transmit-audio input — the same AFSK-over-SSB approach the other in-app digital
/// modes use. Each of the 162 symbols (0-3) keys one of four tones spaced
/// <see cref="WsprProfile.ToneSpacingHz"/> apart, held for <see cref="WsprProfile.SymbolSeconds"/>;
/// the oscillator phase runs continuously across symbol boundaries so there are no clicks and the
/// signal stays inside WSPR's narrow sub-band. (WSJT-X Gaussian-smooths the tone transitions; with
/// WSPR's ~1.46 Hz spacing, hard continuous-phase keying — what simple Si5351/Arduino WSPR beacons
/// use — produces the same decodable signal.) See CLAUDE.md WSPR.
/// </summary>
public static class WsprModulator
{
    /// Render pre-built symbols to audio. Amplitude is the peak sample level (0-1).
    public static float[] Modulate(byte[] symbols, WsprProfile profile, int sampleRate, double amplitude = 0.5)
    {
        if (symbols is null) throw new ArgumentNullException(nameof(symbols));
        int spp = (int)Math.Round(sampleRate * WsprProfile.SymbolSeconds);
        var audio = new float[(long)spp * symbols.Length <= int.MaxValue ? spp * symbols.Length : 0];
        double twoPi = 2.0 * Math.PI;
        double phase = 0.0;
        int k = 0;
        foreach (byte sym in symbols)
        {
            double freq = profile.BaseToneHz + sym * WsprProfile.ToneSpacingHz;
            double dphase = twoPi * freq / sampleRate;
            for (int s = 0; s < spp; s++)
            {
                audio[k++] = (float)(amplitude * Math.Sin(phase));
                phase += dphase;
                if (phase >= twoPi) phase -= twoPi;
            }
        }
        return audio;
    }

    /// Encode a standard WSPR message and render it to audio in one step.
    public static float[] Transmit(string callsign, string grid4, int powerDbm,
        WsprProfile profile, int sampleRate, double amplitude = 0.5)
    {
        byte[] symbols = WsprEncoder.Encode(callsign, grid4, powerDbm);
        return Modulate(symbols, profile, sampleRate, amplitude);
    }
}

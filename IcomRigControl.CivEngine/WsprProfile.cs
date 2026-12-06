namespace IcomRigControl.CivEngine;

/// <summary>
/// WSPR (Weak Signal Propagation Reporter) mode parameters. WSPR is a beacon mode: it sends a
/// fixed, highly-redundant message — callsign + 4-character Maidenhead grid + transmit power in
/// dBm — so weak-signal monitors around the world can report who they hear and how strongly,
/// mapping live propagation. The waveform is continuous-phase 4-FSK: 162 channel symbols, each
/// 0-3, one FSK tone per symbol.
///
/// Every timing/frequency constant here is the standard WSPR-2 value, grounded on the WSJT-X
/// protocol (and Andy Talbot G4JNT's "The WSPR Coding Process"): the keying/tone spacing is
/// 12000/8192 Hz = 1.4648 Hz, the symbol length is 8192/12000 s ≈ 0.683 s, there are 162
/// symbols, so one transmission runs ≈ 110.6 s and must start 1 second into an even UTC minute.
/// The audio occupies only ~6 Hz inside WSPR's 200 Hz sub-band; by convention the tones sit near
/// 1500 Hz within a receiver's 1400-1600 Hz passband. See CLAUDE.md WSPR and the encoder.
/// </summary>
public sealed class WsprProfile
{
    /// Number of channel symbols in one WSPR transmission.
    public const int SymbolCount = 162;
    /// FSK tones (0-3): WSPR is 4-FSK.
    public const int ToneCount = 4;
    /// WSJT reference sample rate used to define the symbol timing (Hz).
    public const double ReferenceSampleRate = 12000.0;
    /// Samples per symbol in the WSJT reference frame; defines the keying rate.
    public const int ReferenceSamplesPerSymbol = 8192;
    /// Keying rate / tone spacing (Hz) = 12000 / 8192 = 1.4648…; both are this same value.
    public const double ToneSpacingHz = ReferenceSampleRate / ReferenceSamplesPerSymbol;
    /// Symbol duration (seconds) = 8192 / 12000 ≈ 0.6827.
    public const double SymbolSeconds = ReferenceSamplesPerSymbol / ReferenceSampleRate;
    /// Total transmission length (seconds) ≈ 110.6.
    public const double TransmissionSeconds = SymbolCount * SymbolSeconds;

    /// Audio frequency (Hz) of tone 0; the other three tones are at BaseToneHz + n*ToneSpacingHz.
    /// 1500 Hz centers the ~6 Hz signal in a receiver's conventional 1400-1600 Hz WSPR passband.
    public double BaseToneHz { get; }

    public WsprProfile(double baseToneHz = 1500.0)
    {
        BaseToneHz = baseToneHz;
    }

    public static readonly WsprProfile Default = new();
}

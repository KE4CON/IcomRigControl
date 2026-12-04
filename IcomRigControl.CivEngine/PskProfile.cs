namespace IcomRigControl.CivEngine;

/// <summary>
/// Audio center frequency, baud rate, and modulation order for a PSK modem. PSK31 is
/// differential BPSK at exactly 31.25 baud (the "31" is the ~31.25 Hz symbol rate) on
/// an audio sub-carrier, classically around 1000 Hz. The faster PSK63/PSK125 variants
/// are the same scheme at 2x/4x the baud, and QPSK versions carry 2 bits per symbol
/// (with convolutional coding) — so this is parameterized now even though the first
/// pass ships and verifies BPSK31 only. See CLAUDE.md PSK31.
/// </summary>
public record PskProfile(double CenterFrequencyHz, double BaudRate, bool Qpsk = false)
{
    /// Standard PSK31: differential BPSK, 31.25 baud, 1000 Hz audio sub-carrier.
    public static readonly PskProfile Bpsk31 = new(CenterFrequencyHz: 1000, BaudRate: 31.25, Qpsk: false);

    /// PSK63 — BPSK at double the baud (future; the engine is baud-parameterized).
    public static readonly PskProfile Bpsk63 = new(CenterFrequencyHz: 1000, BaudRate: 62.5, Qpsk: false);

    /// PSK125 — BPSK at 4x the baud (future).
    public static readonly PskProfile Bpsk125 = new(CenterFrequencyHz: 1000, BaudRate: 125.0, Qpsk: false);

    /// QPSK31 — same 31.25 baud and Varicode as PSK31, but convolutionally coded onto
    /// four phases and Viterbi-decoded, so it copies better in noise (at the cost of being
    /// sideband-sensitive — it cannot be read upside-down the way BPSK can).
    public static readonly PskProfile Qpsk31 = new(CenterFrequencyHz: 1000, BaudRate: 31.25, Qpsk: true);
}

namespace IcomRigControl.CivEngine;

/// <summary>
/// Audio center frequency, symbol rate and kind of a PSK signal. BPSK sends one bit per symbol
/// as "same phase" or "opposite phase". QPSK runs at the same rates and widths with four phase steps
/// and error correction, so it copies better in noise but only on the right sideband. The names follow
/// the rate: PSK31 is 31.25 symbols a second, and 63, 125 and 250 each double it.
/// </summary>
public record PskProfile(double CenterFrequencyHz, double BaudRate, bool Qpsk = false)
{
    public static readonly PskProfile Bpsk31 = new(1000, 31.25);
    public static readonly PskProfile Bpsk63 = new(1000, 62.5);
    public static readonly PskProfile Bpsk125 = new(1000, 125.0);
    public static readonly PskProfile Bpsk250 = new(1000, 250.0);
    public static readonly PskProfile Qpsk31 = new(1000, 31.25, Qpsk: true);
    public static readonly PskProfile Qpsk63 = new(1000, 62.5, Qpsk: true);
    public static readonly PskProfile Qpsk125 = new(1000, 125.0, Qpsk: true);
    public static readonly PskProfile Qpsk250 = new(1000, 250.0, Qpsk: true);

    /// Every mode, in the order the PSK window lists them.
    public static readonly PskProfile[] All =
        { Bpsk31, Bpsk63, Bpsk125, Bpsk250, Qpsk31, Qpsk63, Qpsk125, Qpsk250 };

    /// The name operators use: PSK31, QPSK125 and so on.
    public string Name => (Qpsk ? "QPSK" : "PSK") + (int)Math.Round(BaudRate, MidpointRounding.AwayFromZero);

    /// The mode with this name, or PSK31 when there is none.
    public static PskProfile Find(string name) => Array.Find(All, p => p.Name == name) ?? Bpsk31;
}

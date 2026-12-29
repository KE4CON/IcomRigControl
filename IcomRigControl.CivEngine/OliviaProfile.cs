namespace IcomRigControl.CivEngine;

/// <summary>
/// One Olivia or Contestia setting: the number of tones, the bandwidth in Hz and the audio center.
/// Both modes send one tone at a time out of a set, with heavy error correction. Contestia is Olivia
/// with blocks half as long and a smaller character set: twice as fast, a little less rugged.
///
/// Grounded on fldigi (GPL-3.0-or-later, github.com/w1hkj/fldigi): src/include/jalocha/pj_mfsk.h by
/// Pawel Jalocha SP9VRC, the mode's author, and the mode lists and centers in olivia.cxx and
/// contestia.cxx. The layout is defined at 8000 samples per second; everything here is in those terms.
/// </summary>
public sealed record OliviaProfile(bool Contestia, int Tones, int BandwidthHz, double CenterHz = 1500) : ITextMode
{
    /// The sample rate the modes are defined at.
    public const int BaseRate = 8000;

    public const double MinCenterHz = 1000;
    public const double MaxCenterHz = 2000;

    /// Settings fldigi offers, as (tones, bandwidth). The rest of the grid is not in use on the air.
    private static readonly (int Tones, int Bandwidth)[] Common =
    {
        (4, 125), (4, 250), (4, 500), (4, 1000), (4, 2000),
        (8, 125), (8, 250), (8, 500), (8, 1000), (8, 2000),
        (16, 500), (16, 1000), (16, 2000), (32, 1000), (32, 2000),
        (64, 500), (64, 1000), (64, 2000),
    };

    public static IReadOnlyList<OliviaProfile> OliviaModes { get; } =
        Common.Select(m => new OliviaProfile(false, m.Tones, m.Bandwidth)).ToList();

    public static IReadOnlyList<OliviaProfile> ContestiaModes { get; } =
        Common.Append((16, 250)).OrderBy(m => m.Item1).ThenBy(m => m.Item2)
            .Select(m => new OliviaProfile(true, m.Item1, m.Item2)).ToList();

    /// The name used on the air, such as "Olivia 8/500".
    public string Name => $"{Family} {Tones}/{BandwidthHz}";

    public string Family => Contestia ? "Contestia" : "Olivia";

    /// The setting with this <see cref="Name"/>, or Olivia 8/500 (fldigi's default) if there is none.
    public static OliviaProfile Find(string? name, double centerHz = 1500) =>
        (OliviaModes.Concat(ContestiaModes).FirstOrDefault(m => m.Name == name) ?? new OliviaProfile(false, 8, 500))
        with { CenterHz = Math.Clamp(centerHz, MinCenterHz, MaxCenterHz) };

    /// Bits carried by one tone, which is also the number of characters in a block.
    public int BitsPerSymbol => System.Numerics.BitOperations.Log2((uint)Tones);

    /// Symbols in one error-corrected block.
    public int SymbolsPerBlock => Contestia ? 32 : 64;

    /// Length of one shaped tone, in samples at <see cref="BaseRate"/>. Tones overlap by half.
    public int SymbolLength => 1 << (BitsPerSymbol + 7 - System.Numerics.BitOperations.Log2((uint)BandwidthHz / 125));

    /// Distance between tones' start times, in samples at <see cref="BaseRate"/>.
    public int SymbolSpacing => SymbolLength / 2;

    /// Width of one frequency step, in Hz. Tones are two steps apart.
    public double BinHz => (double)BaseRate / SymbolLength;

    /// The lowest tone, in frequency steps.
    public int FirstCarrierBin
    {
        get
        {
            // Olivia centers on the tones themselves, Contestia on the nominal bandwidth.
            double half = Contestia ? BandwidthHz / 2 : BandwidthHz * (1.0 - 0.5 / Tones) / 2.0;
            return (int)(SymbolLength / 16 * ((CenterHz - half) / 500.0)) + 1;
        }
    }

    public double CharactersPerSecond => (double)BitsPerSymbol * BaseRate / (SymbolsPerBlock * SymbolSpacing);

    /// Seconds one block takes on the air.
    public double BlockSeconds => (double)SymbolsPerBlock * SymbolSpacing / BaseRate;

    public double TextDelaySeconds => 4 * BlockSeconds;

    public double Seconds(string text) => OliviaModulator.Seconds(text, this);
    public float[] Modulate(string text, int sampleRate = 44100) => OliviaModulator.Modulate(text, this, sampleRate);
    public ITextModeReceiver CreateReceiver(int sampleRate = 44100) => new OliviaReceiver(this, sampleRate);

    /// Throws when the setting is not one that can be sent or received.
    public void Validate()
    {
        if (Tones is < 4 or > 64 || !System.Numerics.BitOperations.IsPow2(Tones)
            || BandwidthHz is not (125 or 250 or 500 or 1000 or 2000))
            throw new ArgumentException($"{Name} is not a known setting.");
        if (CenterHz is < MinCenterHz or > MaxCenterHz)
            throw new ArgumentException($"The center must be {MinCenterHz} to {MaxCenterHz} Hz.");
    }
}

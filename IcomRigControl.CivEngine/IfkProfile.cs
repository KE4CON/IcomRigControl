namespace IcomRigControl.CivEngine;

/// <summary>
/// One DominoEX or THOR setting. Both send one of 18 tones at a time, and what counts is how far each tone
/// is from the one before (incremental frequency keying), so tuning is not critical. THOR adds MFSK's
/// error correction. DominoEX was created by Murray Greenman ZL1BPU, THOR by Dave Freese W1HKJ.
///
/// Grounded on fldigi (GPL-3.0-or-later, github.com/w1hkj/fldigi): the tables in dominoex.cxx and thor.cxx.
/// Not built: DominoEX with MultiPSK's error correction (off by default there), the fast THOR 25x4, 50 and
/// 100 modes (a much longer code), and pictures sent in THOR.
/// </summary>
/// <param name="BaseRate">Sample rate the mode is defined at.</param>
/// <param name="SymbolLength">Length of one tone, in samples at that rate.</param>
/// <param name="Spread">Distance between tones, in steps of one symbol rate.</param>
/// <param name="InterleaveDepth">THOR: how far each character's bits are spread out. 0 = no error correction.</param>
public sealed record IfkProfile(string Name, int BaseRate, int SymbolLength, int Spread,
    int InterleaveDepth = 0, double CenterHz = 1500) : ITextMode
{
    public const int Tones = 18;
    public const double MinCenterHz = 1000;
    public const double MaxCenterHz = 2000;

    public static IReadOnlyList<IfkProfile> DominoModes { get; } =
    [
        new("DominoEX Micro", 8000, 4000, 1),
        new("DominoEX 4", 8000, 2048, 2),
        new("DominoEX 5", 11025, 2048, 2),
        new("DominoEX 8", 8000, 1024, 2),
        new("DominoEX 11", 11025, 1024, 1),
        new("DominoEX 16", 8000, 512, 1),
        new("DominoEX 22", 11025, 512, 1),
        new("DominoEX 44", 11025, 256, 2),
        new("DominoEX 88", 11025, 128, 1),
    ];

    public static IReadOnlyList<IfkProfile> ThorModes { get; } =
    [
        new("THOR Micro", 8000, 4000, 1, 4),
        new("THOR 4", 8000, 2048, 2, 10),
        new("THOR 5", 11025, 2048, 2, 10),
        new("THOR 8", 8000, 1024, 2, 10),
        new("THOR 11", 11025, 1024, 1, 10),
        new("THOR 16", 8000, 512, 1, 10),
        new("THOR 22", 11025, 512, 1, 10),
    ];

    public bool Coded => InterleaveDepth > 0;
    public string Family => Coded ? "THOR" : "DominoEX";
    public double SymbolSeconds => (double)SymbolLength / BaseRate;

    /// Distance between tones, in Hz.
    public double ToneSpacingHz => (double)BaseRate / SymbolLength * Spread;

    public double WidthHz => Tones * ToneSpacingHz;
    public double LowestToneHz => CenterHz - (Tones - 1) / 2.0 * ToneSpacingHz;

    /// The very slow Micro settings leave out the start and end marks.
    public bool HasMarks => !Name.EndsWith("Micro");

    public double TextDelaySeconds => IfkReceiver.DelaySeconds(this);

    public double Seconds(string text) => IfkModulator.Seconds(text, this);
    public float[] Modulate(string text, int sampleRate = 44100) => IfkModulator.Modulate(text, this, sampleRate);
    public ITextModeReceiver CreateReceiver(int sampleRate = 44100) => new IfkReceiver(this, sampleRate);

    public static IfkProfile? Find(string? name, double centerHz = 1500) =>
        DominoModes.Concat(ThorModes).FirstOrDefault(m => m.Name == name) is { } mode
            ? mode with { CenterHz = Math.Clamp(centerHz, MinCenterHz, MaxCenterHz) } : null;

    /// Throws when the center is out of range.
    public void Validate()
    {
        if (CenterHz is < MinCenterHz or > MaxCenterHz)
            throw new ArgumentException($"The center must be {MinCenterHz} to {MaxCenterHz} Hz.");
    }
}

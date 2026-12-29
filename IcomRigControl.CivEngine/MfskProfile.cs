namespace IcomRigControl.CivEngine;

/// <summary>
/// One MFSK setting: a tone at a time out of 8, 16 or 32, with error correction spread over many tones.
/// The modes were created by Murray Greenman ZL1BPU and Nino Porcino IZ8BLY.
///
/// Grounded on fldigi (GPL-3.0-or-later, github.com/w1hkj/fldigi), src/mfsk/mfsk.cxx: the table below is
/// its constructor. MFSK64L and MFSK128L (very long interleave) and pictures sent in MFSK are not built.
/// </summary>
/// <param name="BaseRate">Sample rate the mode is defined at.</param>
/// <param name="SymbolLength">Length of one tone, in samples at that rate.</param>
/// <param name="InterleaveDepth">How far each character's bits are spread out in time.</param>
/// <param name="FlushBits">Zero bits that push the last characters through the far receiver.</param>
public sealed record MfskProfile(string Name, int BaseRate, int SymbolLength, int BitsPerSymbol,
    int InterleaveDepth, int FlushBits, double CenterHz = 1500) : ITextMode
{
    public const double MinCenterHz = 1000;
    public const double MaxCenterHz = 2000;

    public static IReadOnlyList<MfskProfile> Modes { get; } =
    [
        new("MFSK4", 8000, 2048, 5, 5, 107),
        new("MFSK8", 8000, 1024, 5, 5, 107),
        new("MFSK11", 11025, 1024, 4, 10, 107),
        new("MFSK16", 8000, 512, 4, 10, 107),
        new("MFSK22", 11025, 512, 4, 10, 107),
        new("MFSK31", 8000, 256, 3, 10, 107),
        new("MFSK32", 8000, 256, 4, 10, 107),
        new("MFSK64", 8000, 128, 4, 10, 180),
        new("MFSK128", 8000, 64, 4, 20, 214),
    ];

    /// The setting with this name, or MFSK16 if there is none.
    public static MfskProfile Find(string? name, double centerHz = 1500) =>
        (Modes.FirstOrDefault(m => m.Name == name) ?? Modes.First(m => m.Name == "MFSK16"))
        with { CenterHz = Math.Clamp(centerHz, MinCenterHz, MaxCenterHz) };

    public string Family => "MFSK";
    public int Tones => 1 << BitsPerSymbol;
    public double SymbolSeconds => (double)SymbolLength / BaseRate;

    /// Distance between tones, in Hz.
    public double ToneSpacingHz => (double)BaseRate / SymbolLength;

    /// From the lowest tone to the highest.
    public double WidthHz => (Tones - 1) * ToneSpacingHz;

    /// Text bits a second: half of what is sent, as the error correction doubles every bit.
    public double BitsPerSecond => BitsPerSymbol / SymbolSeconds / 2;

    public double TextDelaySeconds => MfskReceiver.DelaySeconds(this);

    public double Seconds(string text) => MfskModulator.Seconds(text, this);
    public float[] Modulate(string text, int sampleRate = 44100) => MfskModulator.Modulate(text, this, sampleRate);
    public ITextModeReceiver CreateReceiver(int sampleRate = 44100) => new MfskReceiver(this, sampleRate);

    /// Throws when the center is out of range.
    public void Validate()
    {
        if (CenterHz is < MinCenterHz or > MaxCenterHz)
            throw new ArgumentException($"The center must be {MinCenterHz} to {MaxCenterHz} Hz.");
    }
}

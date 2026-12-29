namespace IcomRigControl.CivEngine;

/// <summary>
/// One Throb or ThrobX setting: every character is one or two of 9 (or 11) tones sounding together, rising
/// and dying away once a symbol, which gives the sound its name. No error correction. Throb was created by
/// Lionel Sear G3PPT (community: f1ult.pages-perso.free.fr, qsl.net/wm2u).
///
/// Grounded on fldigi (GPL-3.0-or-later, github.com/w1hkj/fldigi), throb.cxx, which marks ThrobX4 and the
/// ThrobX line break as its own additions.
/// </summary>
/// <param name="SymbolLength">Length of one character, in samples at <see cref="BaseRate"/>.</param>
public sealed record ThrobProfile(string Name, int SymbolLength, int Tones, double ToneSpacingHz,
    double CenterHz = 1500) : ITextMode
{
    public const int BaseRate = 8000;
    public const double MinCenterHz = 1000;
    public const double MaxCenterHz = 2000;
    private const double Amplitude = 0.8;
    private const double RampShare = 0.2; // of a symbol, at each end

    public static IReadOnlyList<ThrobProfile> Modes { get; } =
    [
        new("Throb1", 8192, 9, 8),
        new("Throb2", 4096, 9, 8),
        new("Throb4", 2048, 9, 16),
        new("ThrobX1", 8192, 11, 7.8125),
        new("ThrobX2", 4096, 11, 7.8125),
        new("ThrobX4", 2048, 11, 15.625),
    ];

    public string Family => "Throb";
    public bool Extended => Tones == 11;

    /// The fastest settings rise and fall the whole time instead of holding a level.
    public bool Rounded => SymbolLength == 2048;

    public double SymbolSeconds => (double)SymbolLength / BaseRate;
    public double WidthHz => Tones * ToneSpacingHz;
    public double LowestToneHz => CenterHz - (Tones - 1) / 2.0 * ToneSpacingHz;
    public double TextDelaySeconds => ThrobReceiver.DelaySeconds(this);

    public static ThrobProfile? Find(string? name, double centerHz = 1500) =>
        Modes.FirstOrDefault(m => m.Name == name) is { } mode
            ? mode with { CenterHz = Math.Clamp(centerHz, MinCenterHz, MaxCenterHz) } : null;

    /// Throws when the center is out of range.
    public void Validate()
    {
        if (CenterHz is < MinCenterHz or > MaxCenterHz)
            throw new ArgumentException($"The center must be {MinCenterHz} to {MaxCenterHz} Hz.");
    }

    public ITextModeReceiver CreateReceiver(int sampleRate = 44100) => new ThrobReceiver(this, sampleRate);

    /// The two tones of every symbol sent for a message (the same one twice when it sounds alone).
    public IReadOnlyList<(int Low, int High)> TonePairs(string text) => ThrobCode.Encode(text, Extended);

    public double Seconds(string text) => TonePairs(text).Count * SymbolSeconds;

    public float[] Modulate(string text, int sampleRate = 44100)
    {
        Validate();
        var symbols = TonePairs(text);
        var audio = new float[(int)(symbols.Count * SymbolSeconds * sampleRate)];
        for (int i = 0; i < audio.Length; i++)
        {
            double seconds = (double)i / sampleRate;
            int symbol = Math.Min(symbols.Count - 1, (int)(seconds / SymbolSeconds));
            seconds -= symbol * SymbolSeconds;
            (int a, int b) = symbols[symbol];
            audio[i] = (float)(Amplitude * Pulse(seconds / SymbolSeconds) * (Tone(a, seconds) + Tone(b, seconds)) / 2);
        }
        return audio;
    }

    private double Tone(int tone, double seconds) => Math.Sin(2 * Math.PI * (LowestToneHz + tone * ToneSpacingHz) * seconds);

    /// The loudness through one symbol, 0 to 1.
    private double Pulse(double part)
    {
        if (Rounded) return 0.5 * (1 - Math.Cos(2 * Math.PI * part));
        double toEdge = Math.Clamp(Math.Min(part, 1 - part) / RampShare, 0, 1);
        return 0.5 * (1 - Math.Cos(Math.PI * toEdge));
    }
}

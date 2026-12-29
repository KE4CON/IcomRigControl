namespace IcomRigControl.CivEngine;

/// <summary>
/// One setting of a typed-text mode that is sent as a whole message, such as "Olivia 8/500" or "MFSK16".
/// The window and the receive service work through this, so a new mode needs no new window.
/// </summary>
public interface ITextMode
{
    /// The name used on the air.
    string Name { get; }

    /// The group the mode belongs to, such as "Olivia".
    string Family { get; }

    /// The audio tone at the middle of the signal.
    double CenterHz { get; }

    /// About how long after it was sent text appears.
    double TextDelaySeconds { get; }

    /// Seconds the radio transmits to send this text.
    double Seconds(string text);

    float[] Modulate(string text, int sampleRate = 44100);

    ITextModeReceiver CreateReceiver(int sampleRate = 44100);
}

public interface ITextModeReceiver
{
    /// Reach further into the noise, at the price of a stray character now and then.
    bool WeakSignals { get; set; }

    /// True while a signal is being copied.
    bool IsCopying { get; }

    /// Strength of the signal. The scale is the mode's own.
    double SignalToNoise { get; }

    /// How far the signal sits above (+) or below (-) the center, in Hz.
    double OffsetHz { get; }

    /// Takes captured audio and returns any newly decoded text. A backspace is returned as '\b'.
    string Feed(ReadOnlySpan<float> audio);
}

/// All the typed-text modes the shared window offers.
public static class TextModes
{
    public const string Default = "Olivia 8/500"; // also where fldigi starts

    public static IReadOnlyList<ITextMode> All { get; } =
        [.. OliviaProfile.OliviaModes, .. OliviaProfile.ContestiaModes, .. MfskProfile.Modes,
         .. IfkProfile.DominoModes, .. IfkProfile.ThorModes, .. ThrobProfile.Modes];

    public static IReadOnlyList<string> Families { get; } = All.Select(m => m.Family).Distinct().ToList();

    /// The setting to start with in a family.
    public static string UsualIn(string family) => family switch
    {
        "Contestia" => "Contestia 8/500",
        "MFSK" => "MFSK16",
        "DominoEX" => "DominoEX 11",
        "THOR" => "THOR 16",
        "Throb" => "Throb2",
        _ => Default,
    };

    /// The mode with this name at this center, or <see cref="Default"/> if there is none.
    public static ITextMode Find(string? name, double centerHz = 1500) =>
        MfskProfile.Modes.Any(m => m.Name == name) ? MfskProfile.Find(name, centerHz)
        : IfkProfile.Find(name, centerHz) ?? (ITextMode?)ThrobProfile.Find(name, centerHz) ?? (ITextMode)OliviaProfile.Find(name, centerHz);
}

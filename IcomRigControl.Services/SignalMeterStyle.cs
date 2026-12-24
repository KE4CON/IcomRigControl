namespace IcomRigControl.Services;

/// <summary>
/// How the Console layout's SIGNAL box shows the S-meter (Jim, 2026-12-24): the segmented bar (the
/// default) or a needle meter. Chosen in Settings > Appearance and stored as
/// <see cref="AppSettings.SignalMeterStyle"/>. Anything other than "Needle" means the bar, so older
/// settings files keep the bar.
/// </summary>
public static class SignalMeterStyle
{
    public const string Bar = "Bar";
    public const string Needle = "Needle";

    /// <summary>True when the saved choice is the needle meter.</summary>
    public static bool IsNeedle(string? style) =>
        string.Equals(style, Needle, System.StringComparison.OrdinalIgnoreCase);
}

using System;
using System.Collections.Generic;

namespace IcomRigControl.Services;

/// <summary>
/// Which section of the Console layout's "Knobs &amp; switches" area each radio control sits in.
/// Jim, 2026-12-24: instead of long rows of knobs and switches, group them by what they do, each
/// group with its own picture or meter beside it, the way the radio's own panel and screens group
/// them, so turning a knob shows right there what it changes. This table is the one place that says
/// where a control goes, so moving a control to another section is a one-line change here.
/// Anything not listed lands in <see cref="Radio"/>, so a control added later is never lost.
/// </summary>
public static class ControlSections
{
    public const string Receiver = "Receiver";
    public const string Filter = "Filter";
    public const string Noise = "Noise";
    public const string Transmit = "Transmit";
    public const string Cw = "CW";
    public const string Fm = "FM";
    public const string Radio = "Radio";

    /// <summary>The sections in the order they are laid out.</summary>
    public static IReadOnlyList<string> All { get; } = new[] { Receiver, Filter, Noise, Transmit, Cw, Fm, Radio };

    // Keyed by the control's label as the radio panel names it (knob label, switch label or the
    // name of a multi-choice control). Labels are what the operator sees, so they are stable.
    private static readonly Dictionary<string, string> ByLabel = new(StringComparer.OrdinalIgnoreCase)
    {
        // Receiver: what reaches the speaker, and how sensitive the receiver is.
        ["AF / volume"] = Receiver, ["RF gain"] = Receiver, ["Squelch"] = Receiver,
        ["Preamp"] = Receiver, ["ATT 20dB"] = Receiver, ["AGC"] = Receiver, ["AGC time"] = Receiver,
        ["IP+"] = Receiver, ["RX ANT"] = Receiver,

        // Receive filter: everything that changes the passband picture.
        ["PBT 1"] = Filter, ["PBT 2"] = Filter, ["Filter"] = Filter, ["Filter shape"] = Filter,
        ["Notch"] = Filter, ["Notch pos"] = Filter, ["Notch width"] = Filter, ["TPF"] = Filter,

        // Noise.
        ["NB"] = Noise, ["NB level"] = Noise, ["NR"] = Noise, ["NR level"] = Noise, ["ANF"] = Noise,

        // Transmit.
        ["RF power"] = Transmit, ["Mic gain"] = Transmit, ["COMP"] = Transmit, ["Comp"] = Transmit,
        ["MONI"] = Transmit, ["Monitor"] = Transmit, ["VOX"] = Transmit, ["VOX gain"] = Transmit,
        ["Anti-VOX"] = Transmit, ["TX width"] = Transmit, ["Split"] = Transmit, ["XFC"] = Transmit,
        ["Radio TX inhibit"] = Transmit,

        // CW (shown in CW modes only).
        ["CW speed"] = Cw, ["CW pitch"] = Cw, ["BK-IN"] = Cw, ["BK-IN delay"] = Cw,
        ["APF"] = Cw, ["APF peak"] = Cw,

        // FM and tones (shown in FM and DV only).
        ["Tone"] = Fm, ["TSQL"] = Fm, ["DTCS"] = Fm, ["DSQL"] = Fm, ["Tone type"] = Fm,

        // Radio settings you rarely touch.
        ["Dial lock"] = Radio, ["Backlight"] = Radio, ["Radio TS"] = Radio, ["CI-V out (ANT)"] = Radio,
    };

    /// <summary>Every label the table places (for the test that keeps it in step with the panel).</summary>
    public static IEnumerable<string> ListedLabels => ByLabel.Keys;

    /// <summary>The section a control with this label belongs in; <see cref="Radio"/> if unlisted.</summary>
    public static string For(string label) =>
        ByLabel.TryGetValue(label ?? "", out var s) ? s : Radio;

    /// <summary>True for the modes the CW section is shown in.</summary>
    public static bool ShowsCw(string? mode) => mode is "CW" or "CW-R";

    /// <summary>True for the modes the FM &amp; tones section is shown in (DV carries the IC-705's D-STAR squelch).</summary>
    public static bool ShowsFm(string? mode) => mode is "FM" or "WFM" or "DV";
}

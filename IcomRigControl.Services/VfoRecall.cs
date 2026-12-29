using System.Collections.Generic;
using System.Globalization;
using IcomRigControl.RigModel;

namespace IcomRigControl.Services;

/// The FM repeater settings of one VFO as the program last read them while that VFO was in use:
/// duplex direction, offset, and the two tones with their on/off switches.
public sealed record VfoFmSettings(DuplexReading Duplex, long OffsetHz, bool ToneOn, double? ToneHz,
                                   bool ToneSquelchOn, double? ToneSquelchHz)
{
    /// True when there is anything worth showing (a duplex shift or a tone switched on).
    public bool HasAnything => Duplex is DuplexReading.Minus or DuplexReading.Plus || ToneOn || ToneSquelchOn;
}

/// <summary>
/// Remembers each frequency's FM repeater settings while it is the VFO in use, so the IC-705
/// frequency area can show them under the OTHER VFO later (Jim, 2026-12-24). The radio cannot be
/// asked for the other VFO's tones or offset (only 25 / 26 have an "unselected" form), so this is
/// the honest substitute: values the program really read, keyed by the exact frequency, shown
/// marked "remembered", and nothing when that frequency was never in use. The program never
/// swaps VFOs to read them. Pure and in memory only (cleared when the program closes).
/// </summary>
public sealed class VfoRecall
{
    /// How many frequencies are kept; the oldest is forgotten first.
    public const int Capacity = 64;

    private readonly Dictionary<long, VfoFmSettings> _byHz = new();
    private readonly LinkedList<long> _order = new();

    /// Remember the settings seen while <paramref name="frequencyHz"/> was the VFO in use.
    public void Remember(long frequencyHz, VfoFmSettings settings)
    {
        if (frequencyHz <= 0) return;
        if (_byHz.ContainsKey(frequencyHz)) _order.Remove(frequencyHz);
        _byHz[frequencyHz] = settings;
        _order.AddLast(frequencyHz);
        while (_order.Count > Capacity)
        {
            _byHz.Remove(_order.First!.Value);
            _order.RemoveFirst();
        }
    }

    /// The settings last seen on exactly this frequency, or null if it was never in use.
    public VfoFmSettings? Recall(long frequencyHz) =>
        _byHz.TryGetValue(frequencyHz, out var s) ? s : null;

    public int Count => _byHz.Count;
}

/// The words for the IC-705 frequency area (pure, for tests and the view-model).
public static class VfoReadout
{
    /// The IC-705's two VFO captions. The letter A / B appears only when the program itself chose
    /// A or B (command 07 has no read form, so after a change on the radio the letter is unknown):
    /// "VFO A · RECEIVE + TRANSMIT" / "VFO B · OTHER VFO", or "VFO IN USE · ..." / "OTHER VFO".
    public static (string Main, string Other) Captions(SelectedVfo vfo, bool split)
    {
        string main = vfo switch { SelectedVfo.A => "VFO A", SelectedVfo.B => "VFO B", _ => "VFO IN USE" };
        string? other = vfo switch { SelectedVfo.A => "VFO B", SelectedVfo.B => "VFO A", _ => null };
        string mainRole = split ? "RECEIVE" : "RECEIVE + TRANSMIT";
        string otherRole = split ? "TRANSMIT (SPLIT)" : "OTHER VFO";
        return ($"{main} · {mainRole}", other is null ? otherRole : $"{other} · {otherRole}");
    }

    /// "DUP−" / "DUP+" or empty, for the chip beside the mode.
    public static string DuplexChip(DuplexReading d) => d switch
    {
        DuplexReading.Minus => "DUP−",
        DuplexReading.Plus => "DUP+",
        _ => "",
    };

    /// "TSQL" when tone squelch is on, else "TONE" when the repeater tone is on, else empty.
    public static string ToneChip(bool toneOn, bool toneSquelchOn) =>
        toneSquelchOn ? "TSQL" : toneOn ? "TONE" : "";

    /// The transmit frequency through a repeater: receive ± offset (receive itself when simplex).
    public static long TransmitHz(long receiveHz, DuplexReading d, long offsetHz) => d switch
    {
        DuplexReading.Minus => receiveHz - offsetHz,
        DuplexReading.Plus => receiveHz + offsetHz,
        _ => receiveHz,
    };

    /// The line under the VFO in use, in FM only: "Repeater: transmit 146.190.000 (offset −0.600 MHz)
    /// · tone 103.5 Hz · tone squelch off". Empty when there is neither a duplex shift nor a tone.
    public static string RepeaterLine(long receiveHz, VfoFmSettings s)
    {
        if (!s.HasAnything) return "";
        var parts = new List<string>();
        if (s.Duplex is DuplexReading.Minus or DuplexReading.Plus)
            parts.Add($"Repeater: transmit {FormatHz(TransmitHz(receiveHz, s.Duplex, s.OffsetHz))} " +
                      $"(offset {(s.Duplex == DuplexReading.Minus ? "−" : "+")}{FormatOffsetMhz(s.OffsetHz)} MHz)");
        else
            parts.Add("Simplex");
        parts.Add(ToneText(s));
        parts.Add(s.ToneSquelchOn ? $"tone squelch {FormatTone(s.ToneSquelchHz)}" : "tone squelch off");
        return string.Join(" · ", parts);
    }

    /// The line under the OTHER VFO: its settings as last seen while it was in use, marked as
    /// remembered. Empty when nothing was ever seen on that frequency (never a guess).
    public static string RememberedLine(VfoFmSettings? s)
    {
        if (s is null || !s.HasAnything) return "";
        var parts = new List<string>();
        if (s.Duplex is DuplexReading.Minus or DuplexReading.Plus)
            parts.Add($"{DuplexChip(s.Duplex)} {FormatOffsetMhz(s.OffsetHz)} MHz");
        parts.Add(ToneText(s));
        if (s.ToneSquelchOn) parts.Add($"tone squelch {FormatTone(s.ToneSquelchHz)}");
        return "Remembered from when it was in use: " + string.Join(" · ", parts);
    }

    private static string ToneText(VfoFmSettings s) => s.ToneOn ? $"tone {FormatTone(s.ToneHz)}" : "no tone";

    private static string FormatTone(double? hz) =>
        hz is { } v ? v.ToString("0.0", CultureInfo.InvariantCulture) + " Hz" : "(tone not read yet)";

    private static string FormatOffsetMhz(long hz) =>
        (hz / 1_000_000.0).ToString("0.000", CultureInfo.InvariantCulture);

    /// 146190000 -> "146.190.000" (the same grouping as the big frequency).
    public static string FormatHz(long hz)
    {
        long mhz = hz / 1_000_000, khz = hz / 1_000 % 1_000, rest = hz % 1_000;
        return $"{mhz}.{khz:000}.{rest:000}";
    }
}

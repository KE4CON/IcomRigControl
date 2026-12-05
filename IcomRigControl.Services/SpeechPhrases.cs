using System.Globalization;
using System.Text;

namespace IcomRigControl.Services;

/// <summary>
/// Turns radio state into short, spoken-friendly phrases for the voice announcer.
/// Pure string formatting — no TTS engine, no I/O — so every phrase is unit-testable
/// and the actual speaking (which can't be tested in CI) is isolated in ISpeechService.
///
/// Design notes: frequencies are spoken in megahertz with up to three decimals (how
/// hams say them); modes expand to their spoken form ("USB" → "upper sideband") so a
/// screen-reader-style voice doesn't say "usb"; callsigns are spelled out letter by
/// letter (spaces between characters) so the voice reads "K E 4 C O N", not a word.
/// </summary>
public static class SpeechPhrases
{
    private static readonly Dictionary<string, string> ModeWords = new(StringComparer.OrdinalIgnoreCase)
    {
        ["USB"] = "upper sideband",
        ["LSB"] = "lower sideband",
        ["CW"] = "C W",
        ["CW-R"] = "C W reverse",
        ["AM"] = "A M",
        ["FM"] = "F M",
        ["RTTY"] = "ritty",
        ["RTTY-R"] = "ritty reverse",
        ["DATA"] = "data",
        ["PKT"] = "packet",
        ["DV"] = "digital voice",
    };

    /// e.g. 14074000 → "14.074 megahertz". Trailing zeros are trimmed so 14.100 reads
    /// "14.1 megahertz"; a whole MHz reads "14 megahertz".
    public static string Frequency(long hz)
    {
        double mhz = hz / 1_000_000.0;
        string num = mhz.ToString("0.######", CultureInfo.InvariantCulture);
        return $"{num} megahertz";
    }

    /// The spoken form of a mode token; unknown modes are spelled out letter by letter.
    public static string Mode(string? mode)
    {
        if (string.IsNullOrWhiteSpace(mode)) return "unknown mode";
        string m = mode.Trim();
        return ModeWords.TryGetValue(m, out string? word) ? word : SpellOut(m);
    }

    /// "14.074 megahertz, upper sideband".
    public static string FrequencyAndMode(long hz, string? mode) =>
        $"{Frequency(hz)}, {Mode(mode)}";

    /// Spoken S-meter. "no signal" at S0, otherwise "S 9"; above S9 adds the dB over.
    public static string SMeter(int s, double dbm)
    {
        if (s <= 0) return "no signal";
        if (s >= 9 && dbm > -73) // -73 dBm is the S9 reference on HF
        {
            int over = (int)Math.Round(dbm + 73);
            if (over >= 10) return $"S 9 plus {over}";
        }
        return $"S {s}";
    }

    /// A full on-demand status read: frequency, mode, and current signal.
    public static string Status(long hz, string? mode, int s, double dbm) =>
        $"{FrequencyAndMode(hz, mode)}. {SMeter(s, dbm)}.";

    /// A DX "new one!" alert. The callsign is spelled out so the voice reads letters.
    public static string NewEntity(string entity, string? callsign)
    {
        string call = string.IsNullOrWhiteSpace(callsign) ? "" : $" {SpellOut(callsign.Trim())}";
        return $"New one. {entity}.{call}";
    }

    /// The FCC 10-minute identify reminder.
    public static string IdReminder() =>
        "Identify your station. The ten minute F C C I D is due.";

    /// SWR protection tripped: the finals are being protected.
    public static string SwrTrip(double swr) =>
        $"Warning. High S W R, {swr.ToString("0.0", CultureInfo.InvariantCulture)} to one. Transmit inhibited.";

    // Insert spaces between characters so TTS reads them individually: "KE4CON" → "K E 4 C O N".
    private static string SpellOut(string s)
    {
        var sb = new StringBuilder(s.Length * 2);
        foreach (char c in s)
        {
            if (sb.Length > 0) sb.Append(' ');
            sb.Append(c);
        }
        return sb.ToString();
    }
}

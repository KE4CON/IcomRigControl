using System.Text;

namespace IcomRigControl.Services;

/// <summary>
/// The live QSO values a contest macro can reference. Every field is optional; a
/// missing or blank value expands to an empty string (so a half-filled context
/// never throws and never injects the word "null" into a transmission).
/// </summary>
public readonly record struct ContestMacroContext(
    string? MyCall = null,
    string? TheirCall = null,
    string? RstSent = null,
    string? SerialSent = null,
    string? ExchangeSent = null,
    string? TheirName = null);

/// <summary>
/// Expands a contest "function-key" macro — free text with bracketed placeholders
/// that are filled from the live QSO context. This is the RTTY/contest equivalent
/// of the CW keyer's message memories, but it produces a finished text string the
/// operator can send (e.g. paste into the RTTY transmit box) rather than keying CW.
///
/// Supported placeholders (case-insensitive, square-bracketed so they can never be
/// confused with a real exchange token like a bare "RST"):
///   [MYCALL]  your station callsign
///   [CALL]    the worked station's callsign
///   [RST]     the RST you are sending
///   [SERIAL]  the serial number you are sending, zero-padded to 3 digits (007)
///   [NR]      the serial number you are sending, not padded (7)
///   [EXCH]    your sent exchange (section / state / grid / zone …)
///   [NAME]    the worked station's name
///
/// An unknown placeholder (e.g. a typo like [CAL]) is left exactly as typed rather
/// than silently deleted, so the mistake is visible on screen before it is sent.
/// Pure and deterministic — unit tested; no I/O, no radio, no UI.
/// </summary>
public static class ContestMacroExpander
{
    /// The placeholder names this expander understands, for UI hints / documentation.
    public static readonly IReadOnlyList<string> KnownPlaceholders = new[]
    {
        "MYCALL", "CALL", "RST", "SERIAL", "NR", "EXCH", "NAME"
    };

    public static string Expand(string? template, ContestMacroContext ctx)
    {
        if (string.IsNullOrEmpty(template)) return "";

        var sb = new StringBuilder(template.Length + 16);
        int i = 0;
        while (i < template.Length)
        {
            if (template[i] == '[')
            {
                int close = template.IndexOf(']', i + 1);
                if (close > i)
                {
                    string token = template.Substring(i + 1, close - i - 1);
                    if (TryResolve(token, ctx, out string value))
                    {
                        sb.Append(value);
                        i = close + 1;
                        continue;
                    }
                }
            }
            sb.Append(template[i]);
            i++;
        }
        return sb.ToString();
    }

    private static bool TryResolve(string token, ContestMacroContext ctx, out string value)
    {
        switch (token.Trim().ToUpperInvariant())
        {
            case "MYCALL": value = Upper(ctx.MyCall); return true;
            case "CALL": value = Upper(ctx.TheirCall); return true;
            case "RST": value = Clean(ctx.RstSent); return true;
            case "SERIAL": value = PadSerial(ctx.SerialSent); return true;
            case "NR": value = Clean(ctx.SerialSent); return true;
            case "EXCH": value = Clean(ctx.ExchangeSent); return true;
            case "NAME": value = Clean(ctx.TheirName); return true;
            default: value = ""; return false;
        }
    }

    private static string Clean(string? s) => (s ?? "").Trim();
    private static string Upper(string? s) => Clean(s).ToUpperInvariant();

    /// A numeric serial is shown zero-padded to three digits (the common RTTY/CW
    /// contest convention, e.g. "007"); a non-numeric serial is passed through as-is.
    private static string PadSerial(string? s)
    {
        string t = Clean(s);
        return int.TryParse(t, out int n) && n >= 0 ? n.ToString("D3") : t;
    }
}

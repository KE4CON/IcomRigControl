namespace IcomRigControl.Services;

/// <summary>
/// How a contest counts its multipliers. The score calculator uses this to turn
/// each logged QSO into zero or more multiplier KEYS; the number of DISTINCT keys
/// is the multiplier count.
/// </summary>
public enum MultiplierStrategy
{
    /// No multipliers (score is just points, or just a QSO count).
    None,

    /// The last whitespace-separated token of the received exchange, e.g. the
    /// section in Field Day's "3A IL", the state/province/country in the ARRL
    /// 10-Meter / International DX exchange, or the county/state/province/country
    /// in the Illinois QSO Party exchange. Falls back to the QSO's State field.
    ExchangeToken,

    /// The 4-character Maidenhead grid square (ARRL VHF). Taken from the received
    /// exchange if it looks like a grid, otherwise from the QSO's GridSquare field.
    Grid,

    /// CQ Worked-All-Zones style: the CQ zone number from the received exchange
    /// PLUS the DXCC entity of the callsign (two keys per QSO).
    ZoneAndCountry,

    /// The DXCC entity of the worked callsign, excluding the home entities (USA,
    /// Canada) and Unknown — the multiplier for a W/VE station in the ARRL
    /// International DX Contest. Resolved from the callsign, not the exchange.
    Country,

    /// CQ WPX style: the callsign's WPX prefix (see <see cref="WpxPrefix"/>).
    Prefix
}

/// <summary>
/// Whether a multiplier is counted once overall, once per band, or once per mode.
/// Implemented by prefixing each raw multiplier key with the band or mode before
/// the distinct count, so e.g. "the same entity on 20M and 40M" counts twice under
/// PerBand but once under Total.
/// </summary>
public enum MultiplierScope
{
    Total,
    PerBand,
    PerMode
}

/// <summary>
/// Computes the CQ WPX "prefix" of a callsign — the multiplier unit in the CQ
/// World-Wide WPX Contest. The prefix is the leading letters and the final digit
/// of the normal prefix portion of the call (K5ZD → K5, VE3XYZ → VE3, 2E0ABC →
/// 2E0). A call with no digit gets a 0 appended (RAEM → RA0). Portable
/// designators follow the WPX rules: a single-digit designator replaces the call's
/// own digit (W1AW/4 → W4), and a prefix designator becomes the prefix, with a 0
/// added when it carries no digit (PA/K5ZD → PA0, K5ZD/VE3 → VE3). Pure operating
/// qualifiers (/P, /M, /MM, /QRP, …) are ignored.
///
/// This is a best-effort implementation of the published WPX prefix rules, unit
/// tested against the canonical examples; it is not a substitute for the official
/// rules in genuinely ambiguous cases (which the contest's own log checker settles).
/// </summary>
public static class WpxPrefix
{
    private static readonly HashSet<string> Qualifiers = new(StringComparer.OrdinalIgnoreCase)
    { "P", "M", "MM", "AM", "QRP", "QRPP", "A", "R", "LH", "BCN", "B" };

    public static string Of(string? callsign)
    {
        if (string.IsNullOrWhiteSpace(callsign)) return "";
        string call = callsign.Trim().ToUpperInvariant();

        var parts = call.Split('/', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length == 1)
            return ExtractPrefix(parts[0]);

        // Drop pure operating qualifiers (/P, /M, /QRP, …) — they don't form a prefix.
        var significant = parts.Where(p => !Qualifiers.Contains(p)).ToList();
        if (significant.Count == 0) return ExtractPrefix(parts[0]);
        if (significant.Count == 1) return ExtractPrefix(significant[0]);

        // Two significant parts, e.g. "PA/K5ZD", "K5ZD/4", "K5ZD/VE3". One is the
        // base call, the other the portable designator; the designator wins.
        string a = significant[0];
        string b = significant[1];

        // A single-digit designator replaces the base call's digit (W1AW/4 → W4).
        if (b.Length == 1 && char.IsDigit(b[0])) return ReplaceDigit(a, b[0]);
        if (a.Length == 1 && char.IsDigit(a[0])) return ReplaceDigit(b, a[0]);

        // Otherwise the designator is the part that is NOT a full call (no suffix
        // letters after its digit) — i.e. a bare prefix like "PA" or "VE3". If both
        // look like full calls, the part after the slash is taken as the designator.
        bool aIsFullCall = LooksLikeFullCall(a);
        bool bIsFullCall = LooksLikeFullCall(b);
        if (aIsFullCall && !bIsFullCall) return ExtractPrefix(b);
        if (bIsFullCall && !aIsFullCall) return ExtractPrefix(a);
        return ExtractPrefix(b);
    }

    /// The prefix is everything up to and including the last digit; a call with no
    /// digit takes its first two letters plus a "0".
    private static string ExtractPrefix(string s)
    {
        int lastDigit = -1;
        for (int i = 0; i < s.Length; i++)
            if (char.IsDigit(s[i])) lastDigit = i;

        if (lastDigit >= 0) return s[..(lastDigit + 1)];

        // No digit at all (e.g. RAEM) → leading letters + 0.
        string letters = new string(s.TakeWhile(char.IsLetter).Take(2).ToArray());
        return (letters.Length == 0 ? s : letters) + "0";
    }

    /// Replace the trailing digit of a call's prefix with a new digit (for /0–/9).
    private static string ReplaceDigit(string baseCall, char digit)
    {
        string prefix = ExtractPrefix(baseCall);
        string letters = new string(prefix.TakeWhile(char.IsLetter).ToArray());
        if (letters.Length == 0) letters = new string(prefix.Where(char.IsLetter).ToArray());
        return letters + digit;
    }

    /// A "full" call has at least one digit and at least one letter AFTER its last
    /// digit (the suffix) — distinguishing "K5ZD" from a bare prefix like "PA"/"VE3".
    private static bool LooksLikeFullCall(string s)
    {
        int lastDigit = -1;
        for (int i = 0; i < s.Length; i++)
            if (char.IsDigit(s[i])) lastDigit = i;
        if (lastDigit < 0) return false;
        for (int i = lastDigit + 1; i < s.Length; i++)
            if (char.IsLetter(s[i])) return true;
        return false;
    }
}

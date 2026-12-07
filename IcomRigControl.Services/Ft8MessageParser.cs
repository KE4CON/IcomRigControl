using System;
using System.Linq;
using System.Text.RegularExpressions;

namespace IcomRigControl.Services;

/// <summary>
/// Best-effort parser for the short text inside an FT8/FT4/MSK144 decode line
/// (the "message" field of a <see cref="WsjtxDecode"/>). It is NOT a full FT8
/// message-grammar decoder — WSJT-X already did the hard decoding — it just picks
/// out the few things a traffic monitor highlights: is this a CQ, which station
/// is of interest, and any Maidenhead grid or signal report in the line.
///
/// The FT8 "standard message" forms it targets (see the WSJT-X operating guide):
///   CQ CALL GRID            e.g. "CQ K1ABC FN42"
///   CQ DX CALL GRID         e.g. "CQ DX K1ABC FN42"   (DX / NA / a 3-digit directed CQ)
///   CALL1 CALL2 GRID        e.g. "K1ABC W9XYZ EN37"
///   CALL1 CALL2 REPORT      e.g. "K1ABC W9XYZ -11"
///   CALL1 CALL2 R REPORT    e.g. "K1ABC W9XYZ R-09"
///   CALL1 CALL2 RRR|RR73|73 e.g. "K1ABC W9XYZ 73"
/// For a reply, the station a listener would want to work is the *sender*
/// (CALL2); for a CQ it is the caller. That is what <see cref="Ft8Decoded.Call"/>
/// reports. Anything it can't classify comes back as a non-CQ line with nulls.
/// </summary>
public static class Ft8MessageParser
{
    // A 4-character Maidenhead grid: two letters A-R, two digits.
    private static readonly Regex GridRe = new("^[A-R]{2}[0-9]{2}$", RegexOptions.IgnoreCase | RegexOptions.Compiled);
    // A signal report: an optionally-R-prefixed signed integer, e.g. -11, +03, R-09.
    private static readonly Regex ReportRe = new("^R?[-+][0-9]{1,2}$", RegexOptions.Compiled);
    // A plausible callsign token: letters+digits (and optional /P, /MM, country prefixes),
    // containing at least one digit and at least one letter, 3+ chars. Compound calls
    // with a slash are allowed. Deliberately loose — WSJT-X already validated it.
    private static readonly Regex CallRe = new("^[A-Z0-9]{1,3}/?[A-Z0-9]{2,}(/[A-Z0-9]{1,3})?$", RegexOptions.IgnoreCase | RegexOptions.Compiled);

    // Tokens that are directed-CQ qualifiers or acknowledgements, never callsigns/grids.
    private static readonly string[] NonCallWords = { "CQ", "DX", "QRZ", "DE", "R", "RR73", "RRR", "73", "TEST", "NA", "SA", "EU", "AS", "AF", "OC", "POTA", "SOTA" };

    public static Ft8Decoded Parse(string? message)
    {
        if (string.IsNullOrWhiteSpace(message))
            return new Ft8Decoded(false, null, null, null);

        var tokens = message.Trim().Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        if (tokens.Length == 0)
            return new Ft8Decoded(false, null, null, null);

        string? grid = tokens.FirstOrDefault(IsGrid);
        string? report = tokens.FirstOrDefault(t => ReportRe.IsMatch(t));

        bool isCq = tokens[0].Equals("CQ", StringComparison.OrdinalIgnoreCase)
                    || tokens[0].Equals("QRZ", StringComparison.OrdinalIgnoreCase);

        if (isCq)
        {
            // First real callsign-looking token after the CQ/QRZ and any directed qualifier.
            string? caller = tokens.Skip(1).FirstOrDefault(IsCall);
            return new Ft8Decoded(true, caller, grid, null);
        }

        // Reply form "CALL1 CALL2 …": the sender is the second callsign token.
        var calls = tokens.Where(IsCall).ToList();
        string? interest = calls.Count >= 2 ? calls[1] : calls.FirstOrDefault();
        return new Ft8Decoded(false, interest, grid, report);
    }

    private static bool IsGrid(string t) => GridRe.IsMatch(t);

    private static bool IsCall(string t)
    {
        if (NonCallWords.Contains(t, StringComparer.OrdinalIgnoreCase)) return false;
        if (IsGrid(t) || ReportRe.IsMatch(t)) return false;
        if (!CallRe.IsMatch(t)) return false;
        bool hasDigit = t.Any(char.IsDigit);
        bool hasLetter = t.Any(char.IsLetter);
        return hasDigit && hasLetter;
    }
}

/// What <see cref="Ft8MessageParser"/> pulled out of one decode line.
/// <paramref name="Call"/> is the station of interest (the CQ caller, or the
/// sender of a reply); null when none could be identified.
public readonly record struct Ft8Decoded(bool IsCq, string? Call, string? Grid, string? Report);

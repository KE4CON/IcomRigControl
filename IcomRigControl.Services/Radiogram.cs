using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;

namespace IcomRigControl.Services;

/// <summary>
/// The precedence (urgency) of an NTS radiogram, in the National Traffic System's order.
/// On the form these are written as the single letters R / W / P, or the word EMERGENCY
/// spelled out in full (never abbreviated), per ARRL FSD-218.
/// </summary>
public enum RadiogramPrecedence
{
    Routine = 0,
    Welfare = 1,
    Priority = 2,
    Emergency = 3,
}

/// <summary>
/// One ARRL / National Traffic System (NTS) radiogram — a formal written message passed by
/// amateur radio. The fields mirror the official ARRL radiogram form: a preamble (number,
/// precedence, optional handling instructions, station of origin, check, place of origin,
/// optional time filed, date), the addressee block, the text, and the signature. Immutable;
/// the view-model swaps a row for an edited copy. Persisted in AppSettings as a positional
/// record (same mechanism as ScheduledTask).
///
/// <para><see cref="Check"/> is NOT stored — it is always computed from the text by
/// <see cref="NtsRadiogram.CheckString"/>, so it can never drift from the message body.</para>
/// </summary>
public record Radiogram(
    int Number,
    RadiogramPrecedence Precedence,
    string StationOfOrigin,
    string PlaceOfOrigin,
    string FiledDate,
    string ToBlock,
    string Text,
    string Signature,
    string HandlingInstructions = "",
    string TimeFiled = "",
    bool Test = false,
    bool Arl = false,
    string Status = "Draft",
    DateTime CreatedUtc = default);

/// <summary>
/// Pure, deterministic helpers for ARRL / NTS radiograms — the "check" (text word count),
/// the precedence code, the formatted preamble line, and a printable / on-air rendering of
/// the whole message. No clock, no disk, no radio, so every line is unit-testable and the
/// output diffs cleanly. GROUNDED on ARRL FSD-218 and the ARRL Methods &amp; Practices
/// Guidelines (never-guess): preamble field order is Number · Precedence · (Handling) ·
/// Station of origin · Check · Place of origin · (Time filed) · Date; precedence letters are
/// R/W/P with EMERGENCY spelled out; exercise traffic carries a "TEST" prefix; and when the
/// text uses ARRL numbered messages the check is prefixed "ARL". Lines use "\r\n".
/// </summary>
public static class NtsRadiogram
{
    /// <summary>The single-letter precedence code (R/W/P) or the word EMERGENCY spelled out.</summary>
    public static string PrecedenceCode(RadiogramPrecedence p) => p switch
    {
        RadiogramPrecedence.Emergency => "EMERGENCY",
        RadiogramPrecedence.Priority => "P",
        RadiogramPrecedence.Welfare => "W",
        _ => "R",
    };

    /// <summary>The full precedence word, for menus and the printable form.</summary>
    public static string PrecedenceWord(RadiogramPrecedence p) => p switch
    {
        RadiogramPrecedence.Emergency => "Emergency",
        RadiogramPrecedence.Priority => "Priority",
        RadiogramPrecedence.Welfare => "Welfare",
        _ => "Routine",
    };

    /// <summary>
    /// The "check" — the count of words/groups in the TEXT only (not the address or
    /// signature). Each whitespace-separated token counts as one, which is the operator
    /// convention: a mixed group, an initial, or a number group each count once.
    /// </summary>
    public static int CountCheck(string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) return 0;
        return text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries).Length;
    }

    /// <summary>The check as written on the form: the count, with an "ARL" prefix when the message uses ARRL numbered radiograms.</summary>
    public static string CheckString(Radiogram r)
    {
        int n = CountCheck(r.Text);
        return r.Arl ? $"ARL {n}" : n.ToString(CultureInfo.InvariantCulture);
    }

    /// <summary>
    /// The formatted preamble line, e.g. "NR 207 R HXG W1AW ARL 5 NEWINGTON CT DEC 6"
    /// (a "TEST" prefix is inserted before the precedence for exercise traffic). Optional
    /// fields (handling instructions, time filed) are omitted when blank.
    /// </summary>
    public static string Preamble(Radiogram r)
    {
        var parts = new List<string> { "NR", r.Number.ToString(CultureInfo.InvariantCulture) };
        if (r.Test) parts.Add("TEST");
        parts.Add(PrecedenceCode(r.Precedence));
        if (!string.IsNullOrWhiteSpace(r.HandlingInstructions)) parts.Add(r.HandlingInstructions.Trim().ToUpperInvariant());
        parts.Add(NormalizeCall(r.StationOfOrigin));
        parts.Add(CheckString(r));
        if (!string.IsNullOrWhiteSpace(r.PlaceOfOrigin)) parts.Add(r.PlaceOfOrigin.Trim().ToUpperInvariant());
        if (!string.IsNullOrWhiteSpace(r.TimeFiled)) parts.Add(r.TimeFiled.Trim().ToUpperInvariant());
        if (!string.IsNullOrWhiteSpace(r.FiledDate)) parts.Add(r.FiledDate.Trim().ToUpperInvariant());
        return string.Join(" ", parts);
    }

    /// <summary>
    /// A printable radiogram: the preamble, the TO block, the text, and the signature, laid
    /// out the way a written radiogram reads. Good for printing or handing off.
    /// </summary>
    public static string ToText(Radiogram r)
    {
        var sb = new StringBuilder();
        void Line(string s = "") => sb.Append(s).Append("\r\n");

        Line("RADIOGRAM");
        Line();
        Line("Preamble:  " + Preamble(r));
        Line();
        Line("TO:");
        foreach (var l in SplitLines(r.ToBlock)) Line("   " + l);
        Line();
        Line("TEXT (check " + CheckString(r) + "):");
        Line("   " + (r.Text ?? "").Trim());
        Line();
        Line("SIGNATURE:");
        Line("   " + (r.Signature ?? "").Trim());
        return sb.ToString();
    }

    /// <summary>
    /// The on-air sending form: the preamble, then the address, the text and the signature
    /// each separated by the prosign "BT" (the "break" that divides a radiogram's parts),
    /// ending with "AR" (end of message) — the sequence an operator voices or sends.
    /// </summary>
    public static string ToTransmit(Radiogram r)
    {
        var sb = new StringBuilder();
        void Line(string s = "") => sb.Append(s).Append("\r\n");

        Line(Preamble(r));
        Line("BT");
        foreach (var l in SplitLines(r.ToBlock)) Line(l);
        Line("BT");
        Line((r.Text ?? "").Trim());
        Line("BT");
        Line((r.Signature ?? "").Trim());
        Line("AR");
        return sb.ToString();
    }

    /// <summary>A one-line summary for the message-log list, e.g. "NR 207 R · to Jane Doe · ARL 5 · Sent".</summary>
    public static string Describe(Radiogram r)
    {
        var parts = new List<string> { $"NR {r.Number} {PrecedenceCode(r.Precedence)}" };
        string to = SplitLines(r.ToBlock).FirstOrDefault() ?? "";
        if (to.Length > 0) parts.Add("to " + to.Trim());
        parts.Add("check " + CheckString(r));
        if (!string.IsNullOrWhiteSpace(r.Status)) parts.Add(r.Status.Trim());
        return string.Join("  ·  ", parts);
    }

    private static string NormalizeCall(string? call) => (call ?? "").Trim().ToUpperInvariant();

    private static IEnumerable<string> SplitLines(string? block)
        => (block ?? "").Replace("\r\n", "\n").Split('\n').Select(l => l.Trim()).Where(l => l.Length > 0);
}

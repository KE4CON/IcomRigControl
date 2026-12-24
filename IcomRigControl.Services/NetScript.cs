using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace IcomRigControl.Services;

/// <summary>
/// What the fill-ins in a net script are replaced with. The times are passed in (not read from
/// the clock here) so the result is testable; the window passes the time each step is shown.
/// </summary>
public sealed record NetScriptValues(
    string NetName,
    string NetControlCall,
    long FrequencyHz,
    string Mode,
    int CheckInCount,
    DateTime UtcNow,
    DateTime LocalNow);

/// <summary>A fill-in the script can use, with what it becomes, for the help text and the manual.</summary>
public sealed record NetScriptFillIn(string Token, string Meaning);

/// <summary>
/// The net script read on screen (net logging, part 6): the words the NCO reads on air, in
/// steps, with fill-ins such as {NET} and {UTC} replaced as each step is shown. Pure text
/// handling, no radio and no disk: a script is only ever read aloud by the operator; nothing
/// here (or in the reading window) transmits.
/// </summary>
public static class NetScript
{
    /// <summary>The fill-ins, in the order the help text lists them. Typed in any case, e.g. {net} or {NET}.</summary>
    public static IReadOnlyList<NetScriptFillIn> FillIns { get; } = new[]
    {
        new NetScriptFillIn("{NET}", "the net's name"),
        new NetScriptFillIn("{NCS}", "the net control station's call"),
        new NetScriptFillIn("{DATE}", "today's date, e.g. Tuesday, December 24, 2026"),
        new NetScriptFillIn("{LOCAL}", "the local time, e.g. 8:02 PM"),
        new NetScriptFillIn("{UTC}", "the time in UTC, e.g. 0102 UTC"),
        new NetScriptFillIn("{FREQ}", "the net's frequency, e.g. 3.923.000 MHz"),
        new NetScriptFillIn("{MODE}", "the mode, e.g. LSB"),
        new NetScriptFillIn("{COUNT}", "how many stations have checked in so far"),
    };

    // Dates and times are written the US way on purpose: the program's guides use American
    // English, and a script read aloud should not change with the computer's region setting.
    private static readonly CultureInfo Us = CultureInfo.GetCultureInfo("en-US");

    private static readonly Regex Token = new(@"\{([A-Za-z]+)\}", RegexOptions.CultureInvariant);

    // A step ends at a blank line, or at a line holding only dashes ("---"), whichever the NCO prefers.
    private static readonly Regex Separator = new(@"^\s*(-{3,})?\s*$", RegexOptions.CultureInvariant);

    /// <summary>
    /// Splits a script into steps: a blank line (or a line of three or more dashes) starts a new
    /// step. Lines inside a step keep their line breaks; leading and trailing space is trimmed;
    /// empty steps are dropped.
    /// </summary>
    public static IReadOnlyList<string> Split(string? script)
    {
        var steps = new List<string>();
        if (string.IsNullOrWhiteSpace(script)) return steps;
        var current = new StringBuilder();
        foreach (var raw in script.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n'))
        {
            if (Separator.IsMatch(raw))
            {
                Flush(current, steps);
                continue;
            }
            if (current.Length > 0) current.Append('\n');
            current.Append(raw.TrimEnd());
        }
        Flush(current, steps);
        return steps;
    }

    private static void Flush(StringBuilder current, List<string> steps)
    {
        var text = current.ToString().Trim();
        if (text.Length > 0) steps.Add(text);
        current.Clear();
    }

    /// <summary>
    /// The steps the reading window shows: the saved net's own script when it has one, otherwise
    /// the window's preamble followed by its closing. Empty when there is nothing to read.
    /// </summary>
    public static IReadOnlyList<string> StepsFor(string? savedNetScript, string? preamble, string? closing)
    {
        if (!string.IsNullOrWhiteSpace(savedNetScript)) return Split(savedNetScript);
        return Split(preamble).Concat(Split(closing)).ToList();
    }

    /// <summary>
    /// Replaces the fill-ins in <paramref name="text"/>. A fill-in whose value isn't known yet
    /// (no net name, no frequency) becomes a bracketed reminder such as "[net name]" so the NCO
    /// never reads out a raw "{NET}". Braces that are not a known fill-in are left as typed.
    /// </summary>
    public static string Fill(string? text, NetScriptValues v)
    {
        if (string.IsNullOrEmpty(text)) return "";
        return Token.Replace(text, m => m.Groups[1].Value.ToUpperInvariant() switch
        {
            "NET" => Known(v.NetName, "[net name]"),
            "NCS" => Known(v.NetControlCall?.Trim().ToUpperInvariant(), "[net control call]"),
            "DATE" => v.LocalNow.ToString("dddd, MMMM d, yyyy", Us),
            "LOCAL" => v.LocalNow.ToString("h:mm tt", Us),
            "UTC" => v.UtcNow.ToString("HHmm", CultureInfo.InvariantCulture) + " UTC",
            "FREQ" => v.FrequencyHz > 0 ? NetLog.FormatFrequency(v.FrequencyHz) : "[frequency]",
            "MODE" => Known(v.Mode?.Trim().ToUpperInvariant(), "[mode]"),
            "COUNT" => v.CheckInCount.ToString(CultureInfo.InvariantCulture),
            _ => m.Value,
        });
    }

    private static string Known(string? value, string reminder) =>
        string.IsNullOrWhiteSpace(value) ? reminder : value.Trim();

    /// <summary>The fill-ins as one help line, e.g. "{NET} the net's name · {NCS} …".</summary>
    public static string FillInHelp() => string.Join(" · ", FillIns.Select(f => $"{f.Token} {f.Meaning}"));

    /// <summary>A sample script for a new saved net: the usual parts of a directed net, as fill-ins.</summary>
    public const string Sample =
        "Good evening. This is {NCS}, net control for the {NET}, on {FREQ}.\n" +
        "Today is {DATE}; the time is {LOCAL}, {UTC}.\n\n" +
        "This is a directed net. Please wait to be called before you transmit.\n\n" +
        "Is there any emergency or priority traffic? Please call now.\n\n" +
        "Stations with traffic for the net, please call now.\n\n" +
        "All stations, please check in now with your call, name and location.\n\n" +
        "Are there any late or additional check-ins?\n\n" +
        "We had {COUNT} check-ins tonight. Thank you all.\n" +
        "This is {NCS}, closing the {NET} at {UTC}, and returning the frequency to normal use.";
}

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace IcomRigControl.Services;

/// <summary>
/// A named macro/script the operator saves and runs. The <see cref="Script"/> is the
/// plain-text program in the little macro language parsed by <see cref="MacroScript"/>.
/// <see cref="FunctionKey"/> is an optional quick-run key ("" or "F1".."F12").
/// </summary>
public sealed record Macro(string Name, string Script, string FunctionKey = "");

/// <summary>The verbs the macro language understands.</summary>
public enum MacroVerb
{
    Freq,    // FREQ 14.074         — set the VFO frequency (MHz with a dot, or plain Hz)
    Mode,    // MODE USB            — set the mode
    Ptt,     // PTT ON | PTT OFF    — key / unkey the transmitter (honors TX-Inhibit)
    Cw,      // CW CQ CQ DE KE4CON  — send text on the radio's CW keyer (honors TX-Inhibit)
    Wait,    // WAIT 2 | WAIT 500ms — pause
    Filter,  // FILTER 1|2|3        — select IF filter
    Split,   // SPLIT ON | SPLIT OFF
    Power,   // POWER ON | POWER OFF
    Say,     // SAY Ready to go     — speak text aloud on the PC (if speech is available)
    Log      // LOG Starting sweep  — write a line to the run log
}

/// <summary>Base type for a parsed macro step.</summary>
public abstract record MacroNode(int LineNumber);

/// <summary>A single action step.</summary>
public sealed record ActionNode(int LineNumber, MacroVerb Verb, string Argument, string RawLine)
    : MacroNode(LineNumber);

/// <summary>A REPEAT … END block. <see cref="Forever"/> loops until stopped.</summary>
public sealed record RepeatNode(int LineNumber, int Count, bool Forever, IReadOnlyList<MacroNode> Children)
    : MacroNode(LineNumber);

/// <summary>A fully parsed, validated program.</summary>
public sealed record MacroProgram(IReadOnlyList<MacroNode> Nodes);

/// <summary>A parse problem, with the 1-based line number it was found on.</summary>
public sealed record MacroParseError(int LineNumber, string Message);

/// <summary>The result of parsing: a program (when Ok) and/or a list of errors.</summary>
public sealed record MacroParseResult(MacroProgram? Program, IReadOnlyList<MacroParseError> Errors)
{
    public bool Ok => Errors.Count == 0 && Program is not null;
}

/// <summary>
/// The macro language: a pure, line-based parser with no radio or I/O, so it is fully
/// unit-testable. One command per line; blank lines and lines starting with '#' or '//'
/// are ignored. REPEAT &lt;n&gt; … END (and REPEAT FOREVER … END) loop a block, and may nest.
/// Every argument is validated at parse time so a saved macro is known-good before it runs.
/// </summary>
public static class MacroScript
{
    /// <summary>The modes a MODE step accepts — mirrors Transceiver.StringToModeCode.</summary>
    public static readonly IReadOnlyList<string> AcceptedModes = new[]
    {
        "LSB", "USB", "AM", "CW", "RTTY", "FM", "CW-R", "RTTY-R", "DV"
    };

    public const int MaxWaitMs = 3_600_000;   // 1 hour
    public const int MaxRepeatCount = 1_000_000;
    public const int MaxCwLength = 30;         // the radio's CW keyer message limit

    /// <summary>Parse a whole script into a program or a list of errors.</summary>
    public static MacroParseResult Parse(string? script)
    {
        var errors = new List<MacroParseError>();
        // A stack of open blocks. The bottom frame (sentinel line 0) is the top level.
        var frames = new Stack<(int Line, int Count, bool Forever, List<MacroNode> Nodes)>();
        frames.Push((0, 0, false, new List<MacroNode>()));

        string[] lines = (script ?? string.Empty).Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');
        for (int i = 0; i < lines.Length; i++)
        {
            int lineNo = i + 1;
            string line = StripComment(lines[i]).Trim();
            if (line.Length == 0) continue;

            string verb = FirstToken(line, out string arg);
            string v = verb.ToUpperInvariant();

            if (v == "REPEAT")
            {
                if (!TryParseRepeat(arg, out int count, out bool forever, out string? repErr))
                    errors.Add(new MacroParseError(lineNo, repErr!));
                frames.Push((lineNo, count, forever, new List<MacroNode>()));
                continue;
            }

            if (v == "END")
            {
                if (frames.Count <= 1)
                {
                    errors.Add(new MacroParseError(lineNo, "END without a matching REPEAT."));
                    continue;
                }
                var frame = frames.Pop();
                frames.Peek().Nodes.Add(new RepeatNode(frame.Line, frame.Count, frame.Forever, frame.Nodes));
                continue;
            }

            if (!TryParseAction(lineNo, v, arg, line, out ActionNode? node, out string? actErr))
                errors.Add(new MacroParseError(lineNo, actErr!));
            else
                frames.Peek().Nodes.Add(node!);
        }

        // Any block still open at the end is a REPEAT without an END.
        while (frames.Count > 1)
        {
            var frame = frames.Pop();
            errors.Add(new MacroParseError(frame.Line, "REPEAT without a matching END."));
        }

        if (errors.Count > 0)
            return new MacroParseResult(null, errors);

        return new MacroParseResult(new MacroProgram(frames.Peek().Nodes), errors);
    }

    private static bool TryParseAction(int lineNo, string verbUpper, string arg, string rawLine,
        out ActionNode? node, out string? error)
    {
        node = null;
        error = null;
        switch (verbUpper)
        {
            case "FREQ":
                if (!TryParseFrequencyHz(arg, out long hz))
                { error = $"FREQ needs a frequency, e.g. 14.074 (MHz) or 14074000 (Hz). Got \"{arg}\"."; return false; }
                node = new ActionNode(lineNo, MacroVerb.Freq, hz.ToString(CultureInfo.InvariantCulture), rawLine);
                return true;

            case "MODE":
                string mode = arg.Trim().ToUpperInvariant();
                if (!AcceptedModes.Contains(mode))
                { error = $"MODE must be one of {string.Join(", ", AcceptedModes)}. Got \"{arg}\"."; return false; }
                node = new ActionNode(lineNo, MacroVerb.Mode, mode, rawLine);
                return true;

            case "PTT":
                return TryOnOff(lineNo, MacroVerb.Ptt, "PTT", arg, rawLine, out node, out error);
            case "SPLIT":
                return TryOnOff(lineNo, MacroVerb.Split, "SPLIT", arg, rawLine, out node, out error);
            case "POWER":
                return TryOnOff(lineNo, MacroVerb.Power, "POWER", arg, rawLine, out node, out error);

            case "CW":
                string cw = arg.Trim();
                if (cw.Length == 0) { error = "CW needs some text to send."; return false; }
                if (cw.Length > MaxCwLength) { error = $"CW text is limited to {MaxCwLength} characters."; return false; }
                node = new ActionNode(lineNo, MacroVerb.Cw, cw, rawLine);
                return true;

            case "WAIT":
                if (!TryParseWaitMs(arg, out int ms))
                { error = $"WAIT needs a time, e.g. 2, 2s, or 500ms (up to 1 hour). Got \"{arg}\"."; return false; }
                node = new ActionNode(lineNo, MacroVerb.Wait, ms.ToString(CultureInfo.InvariantCulture), rawLine);
                return true;

            case "FILTER":
                if (arg.Trim() is not ("1" or "2" or "3"))
                { error = $"FILTER must be 1, 2, or 3. Got \"{arg}\"."; return false; }
                node = new ActionNode(lineNo, MacroVerb.Filter, arg.Trim(), rawLine);
                return true;

            case "SAY":
                string say = arg.Trim();
                if (say.Length == 0) { error = "SAY needs some text to speak."; return false; }
                node = new ActionNode(lineNo, MacroVerb.Say, say, rawLine);
                return true;

            case "LOG":
                node = new ActionNode(lineNo, MacroVerb.Log, arg.Trim(), rawLine);
                return true;

            default:
                error = $"Unknown command \"{verbUpper}\".";
                return false;
        }
    }

    private static bool TryOnOff(int lineNo, MacroVerb verb, string name, string arg, string rawLine,
        out ActionNode? node, out string? error)
    {
        node = null;
        error = null;
        string a = arg.Trim().ToUpperInvariant();
        if (a != "ON" && a != "OFF") { error = $"{name} must be ON or OFF. Got \"{arg}\"."; return false; }
        node = new ActionNode(lineNo, verb, a, rawLine);
        return true;
    }

    private static bool TryParseRepeat(string arg, out int count, out bool forever, out string? error)
    {
        count = 0;
        forever = false;
        error = null;
        string a = arg.Trim();
        if (a.Equals("FOREVER", StringComparison.OrdinalIgnoreCase)) { forever = true; return true; }
        if (int.TryParse(a, NumberStyles.Integer, CultureInfo.InvariantCulture, out count)
            && count >= 1 && count <= MaxRepeatCount)
            return true;
        error = $"REPEAT needs a whole number from 1 to {MaxRepeatCount}, or FOREVER. Got \"{arg}\".";
        return false;
    }

    /// <summary>Parse a FREQ argument to hertz. Reuses the unambiguous profile parser.</summary>
    public static bool TryParseFrequencyHz(string arg, out long hz)
    {
        long? parsed = OperatingProfiles.ParseFrequencyHz(arg);
        hz = parsed ?? 0;
        return parsed is > 0;
    }

    /// <summary>Guaranteed-valid parse used by the runner (argument was validated at parse time).</summary>
    public static long ParseFrequencyHz(string canonicalArg)
        => long.Parse(canonicalArg, CultureInfo.InvariantCulture);

    /// <summary>Parse a WAIT argument ("2", "2.5s", "500ms") to milliseconds.</summary>
    public static bool TryParseWaitMs(string arg, out int ms)
    {
        ms = 0;
        string a = arg.Trim().ToLowerInvariant().Replace(" ", "");
        if (a.Length == 0) return false;

        double scale = 1000.0; // default unit is seconds
        if (a.EndsWith("ms")) { scale = 1.0; a = a[..^2]; }
        else if (a.EndsWith("s")) { scale = 1000.0; a = a[..^1]; }

        if (!double.TryParse(a, NumberStyles.Float, CultureInfo.InvariantCulture, out double value)) return false;
        if (value < 0) return false;
        double msd = value * scale;
        if (msd > MaxWaitMs) return false;
        ms = (int)Math.Round(msd);
        return true;
    }

    /// <summary>Guaranteed-valid WAIT parse for the runner.</summary>
    public static int ParseWaitMs(string canonicalArg)
        => int.Parse(canonicalArg, CultureInfo.InvariantCulture);

    private static string StripComment(string line)
    {
        int hash = line.IndexOf('#');
        int slashes = line.IndexOf("//", StringComparison.Ordinal);
        int cut = -1;
        if (hash >= 0) cut = hash;
        if (slashes >= 0 && (cut < 0 || slashes < cut)) cut = slashes;
        return cut >= 0 ? line[..cut] : line;
    }

    private static string FirstToken(string line, out string rest)
    {
        int sp = IndexOfWhitespace(line);
        if (sp < 0) { rest = ""; return line; }
        rest = line[(sp + 1)..].Trim();
        return line[..sp];
    }

    private static int IndexOfWhitespace(string s)
    {
        for (int i = 0; i < s.Length; i++)
            if (char.IsWhiteSpace(s[i])) return i;
        return -1;
    }
}

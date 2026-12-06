using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace IcomRigControl.CivEngine;

/// <summary>
/// Honest timing analysis of one keyed attempt, measured against the Morse standard. All
/// ratios are relative to the attempt's own dit length (the "unit"): a correct fist sends
/// a dah at 3 units, an intra-character element gap at 1 unit, and a gap between characters
/// at 3 units (PARIS standard). <see cref="Quality"/> is a 0–100 "fist" rating; <see
/// cref="Feedback"/> is plain-language advice. Null ratios mean the attempt had none of
/// that element to measure. Pure data.
/// </summary>
public record CwSendTiming(
    double UnitMs,
    double? DahDitRatio,
    double? ElementGapRatio,
    double? CharGapRatio,
    int Quality,
    string Feedback);

/// <summary>
/// The result of grading a keyed "sending" attempt: what the reader actually heard
/// (<see cref="Decoded"/>, never fudged), whether it matched the target
/// (<see cref="Match"/>), the per-character score, and — only when the decode matched —
/// the timing analysis. Pure data.
/// </summary>
public record CwSendResult(
    string Expected,
    string Decoded,
    bool Match,
    int Total,
    int Correct,
    double AccuracyPercent,
    string Diff,
    CwSendTiming? Timing,
    string Summary);

/// <summary>
/// Grades what a student actually SENT. It decodes the keyed on/off segments with the
/// exact same streaming <see cref="MorseDecoder"/> the live receive reader uses — so the
/// trainer is as strict as copying the student off the air: sloppy keying decodes to the
/// wrong letters and is reported as such, never massaged into a pass. When (and only when)
/// the decode matches the target does it go on to measure the fist's timing against the
/// Morse standard (dah = 3 dits, element gap = 1 dit, character gap = 3 dits).
///
/// GROUNDED timing ideals (never-guess): the 1 : 3 element ratio and the 1 : 3 : 7 spacing
/// of International Morse (PARIS), the same standard <see cref="MorseDecoder"/> is built on.
/// The quality-score penalty weights below are a chosen pedagogical tuning (how harshly to
/// mark a deviation), not a physical constant — documented as such.
///
/// Pure: no audio, no capture, no UI. The keyed segments come either from
/// <see cref="CwKeyTimer"/> (straight-key-on-the-keyboard path) or from
/// <see cref="CwToneDetector"/> (real key/paddle captured off the sound card); grading is
/// identical for both.
/// </summary>
public static class CwSendGrader
{
    /// <param name="keyed">The on/off segments the student keyed, in order.</param>
    /// <param name="expected">The target text they were asked to send.</param>
    /// <param name="initialWpm">Speed the decoder assumes until it locks (matches the
    /// receive reader's default).</param>
    public static CwSendResult Grade(IReadOnlyList<CwSegment> keyed, string expected, double initialWpm = 20)
    {
        string decoded = DecodeExactly(keyed, initialWpm);

        string expNorm = Normalize(expected);
        string gotNorm = Normalize(decoded);
        bool match = expNorm.Length > 0 && expNorm == gotNorm;

        var (total, correct, pct, diff) = ScoreByCharacter(expNorm, gotNorm);

        CwSendTiming? timing = match ? AnalyzeTiming(keyed, expected) : null;

        string summary = BuildSummary(expected, decoded, match, pct, timing);
        return new CwSendResult(expected, decoded, match, total, correct, pct, diff, timing, summary);
    }

    // Feeds every segment through a fresh MorseDecoder and flushes the final in-progress
    // element — exactly what the receive path does at end-of-stream.
    private static string DecodeExactly(IReadOnlyList<CwSegment> keyed, double initialWpm)
    {
        var decoder = new MorseDecoder(initialWpm);
        var sb = new StringBuilder();
        foreach (var seg in keyed) sb.Append(decoder.Add(seg.On, seg.Seconds));
        sb.Append(decoder.Flush());
        return sb.ToString();
    }

    // The sounded characters only: drop whitespace and the <> wrapping a prosign, upper-case.
    private static string Normalize(string? s) =>
        new string((s ?? "")
            .Where(c => !char.IsWhiteSpace(c) && c != '<' && c != '>')
            .Select(char.ToUpperInvariant).ToArray());

    private static (int Total, int Correct, double Pct, string Diff) ScoreByCharacter(string exp, string got)
    {
        int correct = 0;
        var diff = new StringBuilder();
        int n = Math.Max(exp.Length, got.Length);
        for (int i = 0; i < n; i++)
        {
            char? e = i < exp.Length ? exp[i] : (char?)null;
            char? g = i < got.Length ? got[i] : (char?)null;
            if (e is not null && g is not null && e == g) { correct++; diff.Append(e.Value); }
            else if (e is not null && g is not null) diff.Append($"[{e.Value}≠{g.Value}]");
            else if (e is not null) diff.Append($"[{e.Value}?]");
            else diff.Append($"[+{g!.Value}]");
        }
        int total = exp.Length;
        double pct = total == 0 ? 0 : 100.0 * correct / total;
        return (total, correct, pct, diff.ToString());
    }

    // Measured against the attempt's own dit length. Only called when the decode matched,
    // which guarantees the keyed on-count equals the target's ideal element count, so we can
    // read dit/dah truth from the expected pattern and compare durations honestly.
    private static CwSendTiming AnalyzeTiming(IReadOnlyList<CwSegment> keyed, string expected)
    {
        var ons = keyed.Where(s => s.On).Select(s => s.Seconds).ToList();
        var expectedElements = ExpectedElements(expected); // '.' / '-' across all characters

        var ditDurs = new List<double>();
        var dahDurs = new List<double>();
        int n = Math.Min(ons.Count, expectedElements.Count);
        for (int i = 0; i < n; i++)
        {
            if (expectedElements[i] == '-') dahDurs.Add(ons[i]);
            else ditDurs.Add(ons[i]);
        }

        // Unit = the student's own dit length (a dit IS one unit, by definition). If the
        // target happens to contain no dits, fall back to a dah being three units.
        double unit = ditDurs.Count > 0 ? ditDurs.Average()
                    : dahDurs.Count > 0 ? dahDurs.Average() / 3.0
                    : 0;

        double? dahDit = (dahDurs.Count > 0 && unit > 0) ? dahDurs.Average() / unit : (double?)null;

        // Classify the off-gaps by their natural size relative to the unit and report the
        // student's actual spacing ratios (ideal: element gap 1, character gap 3).
        var offs = keyed.Where(s => !s.On).Select(s => s.Seconds).ToList();
        var elementGaps = new List<double>();
        var charGaps = new List<double>();
        if (unit > 0)
            foreach (var g in offs)
            {
                double u = g / unit;
                if (u < 2) elementGaps.Add(g);
                else if (u < 5) charGaps.Add(g);
                // >= 5 units is a word gap; not scored here.
            }

        double? elemGapRatio = (elementGaps.Count > 0 && unit > 0) ? elementGaps.Average() / unit : (double?)null;
        double? charGapRatio = (charGaps.Count > 0 && unit > 0) ? charGaps.Average() / unit : (double?)null;

        int quality = ScoreQuality(dahDit, elemGapRatio, charGapRatio);
        string feedback = BuildFeedback(dahDit, elemGapRatio, charGapRatio);
        return new CwSendTiming(unit * 1000.0, dahDit, elemGapRatio, charGapRatio, quality, feedback);
    }

    // Flattens the target into the ordered dit/dah elements of International Morse.
    private static IReadOnlyList<char> ExpectedElements(string expected)
    {
        var elems = new List<char>();
        for (int pos = 0; pos < expected.Length; pos++)
        {
            char raw = expected[pos];
            if (char.IsWhiteSpace(raw)) continue;
            string? pattern;
            if (raw == '<')
            {
                int close = expected.IndexOf('>', pos + 1);
                if (close < 0) break;
                pattern = MorseCode.EncodeProsign(expected.Substring(pos + 1, close - pos - 1));
                pos = close;
            }
            else pattern = MorseCode.Encode(raw);
            if (pattern is null) continue;
            foreach (char e in pattern) elems.Add(e);
        }
        return elems;
    }

    // 0–100. The penalty weights are a chosen pedagogical tuning (how harshly to mark a
    // deviation from the standard ratios), not a measured constant.
    private static int ScoreQuality(double? dahDit, double? elemGap, double? charGap)
    {
        double penalty = 0;
        if (dahDit is { } r) penalty += Math.Min(45, Math.Abs(r - 3.0) / 3.0 * 100 * 0.6);
        if (elemGap is { } e) penalty += Math.Min(30, Math.Abs(e - 1.0) * 100 * 0.4);
        if (charGap is { } c) penalty += Math.Min(25, Math.Abs(c - 3.0) / 3.0 * 100 * 0.4);
        return (int)Math.Round(Math.Max(0, 100 - penalty));
    }

    private static string BuildFeedback(double? dahDit, double? elemGap, double? charGap)
    {
        var notes = new List<string>();
        if (dahDit is { } r)
        {
            if (r < 2.6) notes.Add($"dahs a touch short ({r:F1}:1 — aim 3:1)");
            else if (r > 3.4) notes.Add($"dahs a touch long ({r:F1}:1 — aim 3:1)");
        }
        if (elemGap is { } e)
        {
            if (e < 0.8) notes.Add("elements bunched together (widen the gaps inside a letter)");
            else if (e > 1.4) notes.Add("gaps inside letters too wide");
        }
        if (charGap is { } c)
        {
            if (c < 2.4) notes.Add("letters run together (leave ~3 dits between them)");
            else if (c > 4.0) notes.Add("extra-long gaps between letters");
        }
        return notes.Count == 0 ? "Clean timing." : "Timing: " + string.Join("; ", notes) + ".";
    }

    private static string BuildSummary(string expected, string decoded, bool match, double pct, CwSendTiming? timing)
    {
        if (match)
        {
            string q = timing is null ? "" : $"  ·  fist {timing.Quality}/100 — {timing.Feedback}";
            return $"✓ Read back exactly as sent: “{decoded}”.{q}";
        }
        string heard = string.IsNullOrEmpty(decoded) ? "(nothing)" : $"“{decoded}”";
        return $"✗ The reader heard {heard}, not “{expected}”. {pct:F0}% correct — send it again, cleanly.";
    }
}

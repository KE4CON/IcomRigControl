using System;
using System.Collections.Generic;
using IcomRigControl.CivEngine;
using Xunit;

namespace IcomRigControl.Tests;

/// <summary>
/// Tests the CW SENDING grader and the straight-key timer. A keyed attempt is reconstructed
/// from exact, standard-timed element durations (dit = 1.2/WPM, dah = 3 dits, gaps 1/3/7) and
/// fed through the same reader used on the air — a correct fist reads back exactly, a sloppy
/// one reads as the wrong letters and is NOT massaged into a pass.
/// </summary>
public class CwSendGraderTests
{
    // Keys text into a CwKeyTimer with the given timing shape. dahUnits/elemGap/charGap are in
    // dit-units so a test can deliberately send bad timing (e.g. short dahs).
    private static CwKeyTimer BuildKeyer(string text, double wpm,
        double dahUnits = 3, double elemGapUnits = 1, double charGapUnits = 3, double wordGapUnits = 7)
    {
        double dit = 1.2 / wpm;
        var k = new CwKeyTimer();
        double t = 0;
        bool firstChar = true;
        foreach (char ch in text)
        {
            if (ch == ' ') { t += wordGapUnits * dit; firstChar = true; continue; }
            string? pat = MorseCode.Encode(ch);
            if (pat is null) continue;
            if (!firstChar) t += charGapUnits * dit;
            for (int i = 0; i < pat.Length; i++)
            {
                if (i > 0) t += elemGapUnits * dit;
                k.KeyDown(t);
                t += (pat[i] == '-' ? dahUnits : 1) * dit;
                k.KeyUp(t);
            }
            firstChar = false;
        }
        return k;
    }

    [Fact]
    public void KeyTimer_IgnoresAutoRepeatAndStraySetup()
    {
        var k = new CwKeyTimer();
        k.KeyUp(0.0);          // stray release before any press — ignored
        k.KeyDown(0.10);
        k.KeyDown(0.11);       // auto-repeat while held — ignored
        k.KeyDown(0.12);
        k.KeyUp(0.16);         // closes a 0.06 s "on"
        Assert.Single(k.Segments);
        Assert.True(k.Segments[0].On);
        Assert.Equal(0.06, k.Segments[0].Seconds, 3);
    }

    [Theory]
    [InlineData("R")]
    [InlineData("PARIS")]
    [InlineData("CQ")]
    public void PerfectKeying_ReadsBackExactly_AndScoresHighFist(string text)
    {
        var keyer = BuildKeyer(text, wpm: 20);
        var r = CwSendGrader.Grade(keyer.Segments, text, initialWpm: 20);

        Assert.Equal(text, r.Decoded.Trim());
        Assert.True(r.Match);
        Assert.Equal(100.0, r.AccuracyPercent, 1);
        Assert.NotNull(r.Timing);
        Assert.True(r.Timing!.Quality >= 90, $"clean fist should score high, got {r.Timing.Quality}");
        Assert.Equal(3.0, r.Timing.DahDitRatio!.Value, 1);
    }

    [Fact]
    public void ShortDahs_MisreadAsDits_FailHonestly()
    {
        // A dah sent at only ~1.3 dits is heard as a dit: "R" (.-.) becomes "..."+? — the reader
        // reports what it actually heard, not the intended letter.
        var keyer = BuildKeyer("R", wpm: 20, dahUnits: 1.3);
        var r = CwSendGrader.Grade(keyer.Segments, "R", initialWpm: 20);

        Assert.False(r.Match);
        Assert.NotEqual("R", r.Decoded.Trim());
        Assert.Null(r.Timing);                 // no fist analysis on a non-match
        Assert.Contains("heard", r.Summary);   // honest "I heard X, not R"
    }

    [Fact]
    public void SlightlyShortDahs_StillDecode_ButLowerFistQuality()
    {
        // Dahs at 2.2 dits still clear the dit/dah threshold, so "C" decodes correctly, but the
        // timing is marked down and the feedback names it.
        var keyer = BuildKeyer("C", wpm: 20, dahUnits: 2.2);
        var r = CwSendGrader.Grade(keyer.Segments, "C", initialWpm: 20);

        Assert.True(r.Match);
        Assert.NotNull(r.Timing);
        Assert.True(r.Timing!.DahDitRatio!.Value < 2.6);
        Assert.True(r.Timing.Quality < 95, $"short dahs should lose points, got {r.Timing.Quality}");
        Assert.Contains("dah", r.Timing.Feedback, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void NothingKeyed_IsNotAMatch()
    {
        var r = CwSendGrader.Grade(new List<CwSegment>(), "E", initialWpm: 20);
        Assert.False(r.Match);
        Assert.Equal("", r.Decoded);
    }
}

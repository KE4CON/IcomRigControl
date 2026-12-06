using System;
using System.Linq;
using IcomRigControl.CivEngine;
using Xunit;

namespace IcomRigControl.Tests;

/// <summary>
/// Tests the Farnsworth CW timing against the ARRL (KE3Z) standard's own published
/// worked example, and sanity-checks the generated audio (tone present, standard timing
/// when effective == character speed, bigger gaps when it is slower).
/// </summary>
public class FarnsworthModulatorTests
{
    [Fact]
    public void Timing_MatchesThePublishedWorkedExample_C18_S5()
    {
        var (dit, charGap, wordGap) = FarnsworthModulator.Timing(18, 5);
        // KE3Z standard worked example: dit 66.7 ms, inter-letter gap 1568.4 ms, word gap 3659.6 ms.
        Assert.Equal(0.0667, dit, 3);
        Assert.Equal(1.5684, charGap, 3);
        Assert.Equal(3.6597, wordGap, 3);
    }

    [Fact]
    public void Timing_ReducesToStandard_WhenEffectiveEqualsCharacterSpeed()
    {
        var (dit, charGap, wordGap) = FarnsworthModulator.Timing(20, 20);
        // Standard timing: inter-letter gap = 3 dits, word gap = 7 dits.
        Assert.Equal(dit * 3, charGap, 6);
        Assert.Equal(dit * 7, wordGap, 6);
    }

    [Fact]
    public void Timing_NeverFasterThanStandard_WhenEffectiveExceedsCharacterSpeed()
    {
        var atCap = FarnsworthModulator.Timing(20, 20);
        var over = FarnsworthModulator.Timing(20, 40); // effective clamped to 20
        Assert.Equal(atCap.CharGapSec, over.CharGapSec, 6);
        Assert.Equal(atCap.WordGapSec, over.WordGapSec, 6);
    }

    [Fact]
    public void Modulate_ProducesAudio_WithEnergy()
    {
        float[] s = FarnsworthModulator.Modulate("PARIS", 18, 9, 600, 44100, 0.6);
        Assert.True(s.Length > 0);
        Assert.True(s.Any(x => Math.Abs(x) > 0.1), "expected audible tone energy");
        Assert.True(s.All(x => x is >= -1f and <= 1f), "samples must stay in range");
    }

    [Fact]
    public void Modulate_FarnsworthIsLongerThanStandard_ForTheSameText()
    {
        int standard = FarnsworthModulator.Modulate("CQ CQ", 18, 18).Length;
        int farnsworth = FarnsworthModulator.Modulate("CQ CQ", 18, 6).Length;
        // Slower effective speed stretches the gaps, so the clip is longer.
        Assert.True(farnsworth > standard);
    }

    [Fact]
    public void Modulate_RendersProsignRunTogether_ShorterThanSeparateLetters()
    {
        // <AR> is A+R keyed as one sound (no inter-character gap); "A R" is two letters
        // with a word gap between them, so it is longer.
        int prosign = FarnsworthModulator.Modulate("<AR>", 18, 9).Length;
        int separate = FarnsworthModulator.Modulate("A R", 18, 9).Length;
        Assert.True(prosign > 0);
        Assert.True(separate > prosign);
    }

    [Fact]
    public void Modulate_UnknownProsign_IsSkippedCleanly()
    {
        // A malformed/unknown prosign token must not throw and must not add tone energy.
        float[] s = FarnsworthModulator.Modulate("<ZZ>", 18, 9);
        Assert.DoesNotContain(s, x => Math.Abs(x) > 0.1);
    }

    [Fact]
    public void Modulate_SkipsUnmappableCharacters_AndTreatsSpaceAsWordGap()
    {
        // A space adds a word gap; an unmappable char (e.g. '#') is skipped without throwing.
        float[] a = FarnsworthModulator.Modulate("E E", 18, 18);
        float[] b = FarnsworthModulator.Modulate("E#E", 18, 18);
        Assert.True(a.Length > b.Length); // the word gap in "E E" is longer than no gap in "E#E"
    }
}

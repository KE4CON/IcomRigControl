using System.Collections.Generic;
using System.Linq;
using IcomRigControl.CivEngine;
using Xunit;

namespace IcomRigControl.Tests;

public class FeldHellFontTests
{
    // Column extraction must match the grounded glyph table and fldigi's end-of-glyph rule.
    [Fact]
    public void GetColumn_I_HasExpectedShapeAndWidth()
    {
        // 'I': the center stroke (column 1) is rows 2..11 -> 0x0FFC; the glyph is 3 columns wide.
        Assert.Equal(0x0FFC, FeldHellFont.GetColumn('I', 1));
        Assert.NotEqual(-1, FeldHellFont.GetColumn('I', 0));
        Assert.NotEqual(-1, FeldHellFont.GetColumn('I', 2));
        Assert.Equal(-1, FeldHellFont.GetColumn('I', 3));
    }

    [Fact]
    public void GetColumn_BlankAndOutOfRange_ReturnMinusOne()
    {
        Assert.Equal(-1, FeldHellFont.GetColumn(' ', 0));  // space is all-blank
        Assert.Equal(-1, FeldHellFont.GetColumn('A', 16)); // column out of range
    }

    [Fact]
    public void Font_CoversFullPrintableAscii()
    {
        for (char c = ' '; c <= '~'; c++)
            Assert.True(FeldHellFont.Glyphs.ContainsKey(c), $"missing glyph for '{c}'");
        Assert.Equal(95, FeldHellFont.Glyphs.Count);
    }
}

public class FeldHellModulatorTests
{
    // Space is framed as four blank columns (fldigi tx_char), with the per-char blank after.
    [Fact]
    public void BuildColumns_SpaceIsBlank_GlyphHasContent()
    {
        var mod = new FeldHellModulator(FeldHellProfile.Default, idleColumns: 0);
        var space = mod.BuildColumns(" ", withIdle: false);
        Assert.All(space, v => Assert.Equal(0, v));

        var letter = mod.BuildColumns("E", withIdle: false);
        Assert.Contains(letter, v => v != 0); // 'E' has lit pixels
        Assert.Equal(0, letter[0]);            // blank column before
        Assert.Equal(0, letter[^1]);           // blank column after
    }

    // Full raster round-trip: text -> framed columns -> OOK audio -> envelope demod -> columns.
    // Proves pixel timing, the bottom-to-top scan order, framing, and edge shaping all reproduce
    // the exact raster that was painted. No idle padding so the column indices line up 1:1.
    [Theory]
    [InlineData("HELLO 73", 44100)]
    [InlineData("HELLO 73", 48000)]
    [InlineData("CQ de KE4CON", 44100)]
    public void RasterRoundTrips(string text, int sampleRate)
    {
        var profile = FeldHellProfile.Default;
        var mod = new FeldHellModulator(profile, idleColumns: 0);

        List<int> cols = mod.BuildColumns(text, withIdle: false);
        int[] pixels = FeldHellModulator.ToPixels(cols);
        float[] audio = mod.ModulatePixels(pixels, sampleRate);

        var demod = new FeldHellDemodulator(profile);
        List<int> recovered = demod.DemodulateColumns(audio, sampleRate, cols.Count);

        Assert.Equal(cols, recovered);
    }

    // Timing sanity: 245 pixels/second, ~180 samples/pixel at 44100.
    [Fact]
    public void Timing_Is245BaudAnd180SamplesPerPixelAt44100()
    {
        Assert.Equal(245.0, FeldHellProfile.PixelRate, 6);
        Assert.Equal(180.0, FeldHellProfile.Default.SamplesPerPixel(44100), 6);
    }
}

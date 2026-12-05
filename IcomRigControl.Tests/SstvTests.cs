using System;
using IcomRigControl.CivEngine;
using Xunit;

namespace IcomRigControl.Tests;

public class SstvColorTests
{
    [Fact]
    public void Byte_MapsTo_1500_To_2300_Hz()
    {
        Assert.Equal(1500.0, SstvColor.FreqForByte(0), 3);
        Assert.Equal(2300.0, SstvColor.FreqForByte(255), 1);  // 255*3.1372549 = 800 → 2300
        Assert.Equal(1900.0, SstvColor.FreqForByte(127.5), 1);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(64)]
    [InlineData(128)]
    [InlineData(200)]
    [InlineData(255)]
    public void FreqForByte_And_ByteForFreq_RoundTrip(int b)
    {
        Assert.Equal(b, SstvColor.ByteForFreq(SstvColor.FreqForByte(b)));
    }

    [Theory]
    [InlineData(0, 0, 0)]
    [InlineData(255, 255, 255)]
    [InlineData(200, 40, 40)]
    [InlineData(40, 180, 60)]
    [InlineData(30, 60, 200)]
    public void Rgb_To_YRyBy_And_Back_RoundTrips(int r, int g, int b)
    {
        var (y, ry, by) = SstvColor.RgbToYRyBy(r, g, b);
        var (r2, g2, b2) = SstvColor.YRyByToRgb(y, ry, by);
        // The YCrCb matrices are not perfect inverses at 8-bit; allow a few levels.
        Assert.InRange(r2, r - 3, r + 3);
        Assert.InRange(g2, g - 3, g + 3);
        Assert.InRange(b2, b - 3, b + 3);
    }
}

public class SstvModeTests
{
    [Fact]
    public void ModesHaveTheGroundedVisCodesAndDimensions()
    {
        Assert.Equal(44, SstvMode.MartinM1.VisCode);
        Assert.Equal(60, SstvMode.ScottieS1.VisCode);
        Assert.Equal(8, SstvMode.Robot36.VisCode);

        Assert.Equal((320, 256), (SstvMode.MartinM1.Width, SstvMode.MartinM1.Lines));
        Assert.Equal((320, 256), (SstvMode.ScottieS1.Width, SstvMode.ScottieS1.Lines));
        Assert.Equal((320, 240), (SstvMode.Robot36.Width, SstvMode.Robot36.Lines));
    }

    // Independent check of the per-element timing constants against the Dayton paper's own
    // published transmission times ("not including cal. header/VIS"): Martin M1 114.3 s,
    // Scottie S1 109.6 s, Robot 36 36 s. A grounding error in any element would shift these.
    [Theory]
    [InlineData(SstvModeId.MartinM1, 114.3)]
    [InlineData(SstvModeId.ScottieS1, 109.6)]
    [InlineData(SstvModeId.Robot36, 36.0)]
    public void ImageBodyDuration_MatchesSpecTransmissionTime(SstvModeId id, double specSeconds)
    {
        const int fs = 48000;
        var mode = SstvMode.Get(id);
        var img = new SstvImage(mode.Width, mode.Lines); // content irrelevant to duration
        float[] audio = SstvModulator.Modulate(img, id, fs);
        double bodySeconds = (double)audio.Length / fs - SstvDemodulator.VisHeaderSeconds;
        Assert.InRange(bodySeconds, specSeconds - 0.1, specSeconds + 0.1);
    }
}

public class SstvRoundTripTests
{
    private static SstvImage Solid(int w, int h, int r, int g, int b)
    {
        var img = new SstvImage(w, h);
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
                img.SetPixel(x, y, r, g, b);
        return img;
    }

    // Average the decoded pixels over a central block, so the per-pixel frequency estimate's
    // noise averages out and we test the mapping, not one noisy sample.
    private static (double R, double G, double B) BlockAverage(SstvImage img)
    {
        int x0 = img.Width / 4, x1 = img.Width * 3 / 4;
        int y0 = img.Height / 4, y1 = img.Height * 3 / 4;
        double r = 0, g = 0, b = 0; int n = 0;
        for (int y = y0; y < y1; y++)
            for (int x = x0; x < x1; x++)
            {
                var (pr, pg, pb) = img.GetPixel(x, y);
                r += pr; g += pg; b += pb; n++;
            }
        return (r / n, g / n, b / n);
    }

    [Theory]
    [InlineData(SstvModeId.MartinM1, 44100)]
    [InlineData(SstvModeId.MartinM1, 48000)]
    [InlineData(SstvModeId.ScottieS1, 48000)]
    [InlineData(SstvModeId.Robot36, 48000)]
    public void SolidColors_RoundTrip_ThroughModulateDemodulate(SstvModeId id, int fs)
    {
        var mode = SstvMode.Get(id);
        // RGB modes: tolerance is tight. Robot 36 goes through the lossy YCrCb matrices.
        int tol = mode.IsColorYRyBy ? 14 : 6;
        foreach (var (r, g, b) in new[] { (0, 0, 0), (255, 255, 255), (128, 128, 128),
                                          (230, 30, 30), (30, 210, 40), (30, 40, 220) })
        {
            var src = Solid(mode.Width, mode.Lines, r, g, b);
            float[] audio = SstvModulator.Modulate(src, id, fs);
            var dec = SstvDemodulator.Demodulate(audio, id, fs);
            var (dr, dg, db) = BlockAverage(dec);
            Assert.InRange(dr, r - tol, r + tol);
            Assert.InRange(dg, g - tol, g + tol);
            Assert.InRange(db, b - tol, b + tol);
        }
    }

    [Fact]
    public void Martin_HorizontalGradient_PreservesLeftToRightPixelOrder()
    {
        // Green ramps 0→255 left to right; prove the scan writes pixels in the right order
        // (a reversed or mis-timed scan would invert or scramble the ramp).
        const int fs = 48000;
        var mode = SstvMode.MartinM1;
        var src = new SstvImage(mode.Width, mode.Lines);
        for (int y = 0; y < mode.Lines; y++)
            for (int x = 0; x < mode.Width; x++)
            {
                int v = x * 255 / (mode.Width - 1);
                src.SetPixel(x, y, 0, v, 0);
            }
        float[] audio = SstvModulator.Modulate(src, SstvModeId.MartinM1, fs);
        var dec = SstvDemodulator.Demodulate(audio, SstvModeId.MartinM1, fs);

        int midY = mode.Lines / 2;
        int gLeft = dec.GetPixel(20, midY).G;
        int gMid = dec.GetPixel(mode.Width / 2, midY).G;
        int gRight = dec.GetPixel(mode.Width - 20, midY).G;
        Assert.True(gLeft < gMid && gMid < gRight, $"ramp not monotonic: {gLeft},{gMid},{gRight}");
        Assert.InRange(gMid, 128 - 20, 128 + 20);
    }
}

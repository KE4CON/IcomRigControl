using System;
using IcomRigControl.CivEngine;
using Xunit;

namespace IcomRigControl.Tests;

public class WsprEncoderTests
{
    // Packing verified against independently published values (Malta ARL write-up of the WSPR
    // coding process): 9H1SIX packs to 67152074, and "JM75" at 37 dBm packs to 1905381. These
    // are external ground truth, not a self-consistency check.
    [Fact]
    public void PackCall_MatchesPublishedValue()
    {
        Assert.Equal(67152074u, WsprEncoder.PackCall("9H1SIX"));
    }

    [Fact]
    public void PackGrid4Power_MatchesPublishedValue()
    {
        Assert.Equal(1905381u, WsprEncoder.PackGrid4Power("JM75", 37));
    }

    // W8ZLW shifts right by one (the digit is at index 1), so it packs as " W8ZLW"; the full
    // 7 significant packed bytes are the WsprSharp reference vector.
    [Fact]
    public void PackMessageBytes_W8ZLW_MatchesWsprSharpVector()
    {
        byte[] data = WsprEncoder.PackMessageBytes("W8ZLW", "AA00", 3);
        byte[] expected7 = { 0xF9, 0x72, 0xF2, 0x8F, 0xBB, 0x90, 0xC0 };
        for (int i = 0; i < 7; i++) Assert.Equal(expected7[i], data[i]);
        // The remaining bytes are the zero tail.
        for (int i = 7; i < data.Length; i++) Assert.Equal(0, data[i]);
    }

    // The full end-to-end vector: "W8ZLW AA00 3" → these exact 162 channel symbols (0-3), from
    // the WsprSharp test suite. This locks packing + convolution + interleave + sync together.
    [Fact]
    public void Encode_W8ZLW_ProducesKnownSymbolSequence()
    {
        byte[] expected =
        {
            3,1,2,2,0,0,0,0,1,0,0,0,3,3,3,2,2,2,1,0,0,1,0,3,3,3,1,0,2,2,
            2,0,0,0,3,2,2,1,2,3,2,2,2,0,0,0,3,2,3,3,2,2,3,1,0,1,2,0,2,3,
            1,0,1,2,2,0,2,1,3,2,1,0,1,0,1,2,1,0,0,1,0,2,3,2,1,1,2,0,0,3,
            3,2,1,2,3,0,2,0,3,2,2,2,2,0,1,2,2,3,0,2,3,1,3,0,3,1,2,0,1,3,
            0,1,0,0,0,1,3,3,2,0,0,0,0,1,0,1,0,0,3,3,2,2,0,0,2,2,2,1,1,2,
            3,0,1,1,2,0,2,3,3,0,2,0,
        };
        byte[] actual = WsprEncoder.Encode("W8ZLW", "AA00", 3);
        Assert.Equal(expected.Length, actual.Length);
        Assert.Equal(expected, actual);
    }

    [Fact]
    public void Encode_IsCaseInsensitive_AndTrims()
    {
        byte[] upper = WsprEncoder.Encode("W8ZLW", "AA00", 3);
        byte[] lower = WsprEncoder.Encode("  w8zlw ", "aa00", 3);
        Assert.Equal(upper, lower);
    }

    [Fact]
    public void Encode_ProducesExactly162SymbolsInRange()
    {
        byte[] s = WsprEncoder.Encode("K1ABC", "FN42", 37);
        Assert.Equal(WsprProfile.SymbolCount, s.Length);
        Assert.All(s, v => Assert.InRange(v, (byte)0, (byte)3));
    }

    [Fact]
    public void SyncVector_Is162BitsOfZeroOrOne()
    {
        Assert.Equal(WsprProfile.SymbolCount, WsprEncoder.Sync.Length);
        Assert.All(WsprEncoder.Sync, v => Assert.InRange(v, (byte)0, (byte)1));
    }

    [Fact]
    public void Encode_RejectsCompoundCallsign()
    {
        Assert.Throws<ArgumentException>(() => WsprEncoder.Encode("PJ4/K1ABC", "FK52", 37));
    }

    [Fact]
    public void Encode_RejectsOutOfRangePower()
    {
        Assert.Throws<ArgumentException>(() => WsprEncoder.Encode("K1ABC", "FN42", 99));
    }
}

public class WsprModulatorTests
{
    // Recover each symbol from its own audio window by a 4-tone Goertzel; the loudest tone is the
    // symbol. The modulator must render exactly the symbols the encoder produced.
    [Theory]
    [InlineData(44100)]
    [InlineData(48000)]
    public void Modulate_ThenRecover_RoundTrips(int sampleRate)
    {
        byte[] symbols = WsprEncoder.Encode("K1ABC", "FN42", 37);
        var profile = new WsprProfile(1500.0);
        float[] audio = WsprModulator.Modulate(symbols, profile, sampleRate);

        int spp = (int)Math.Round(sampleRate * WsprProfile.SymbolSeconds);
        Assert.Equal(spp * symbols.Length, audio.Length);

        for (int i = 0; i < symbols.Length; i++)
        {
            int best = 0;
            double bestMag = -1;
            for (int tone = 0; tone < WsprProfile.ToneCount; tone++)
            {
                double f = profile.BaseToneHz + tone * WsprProfile.ToneSpacingHz;
                double mag = Goertzel(audio, i * spp, spp, f, sampleRate);
                if (mag > bestMag) { bestMag = mag; best = tone; }
            }
            Assert.Equal(symbols[i], (byte)best);
        }
    }

    [Fact]
    public void Transmit_HasTheStandardWsprLength()
    {
        const int sr = 44100;
        float[] audio = WsprModulator.Transmit("K1ABC", "FN42", 37, new WsprProfile(), sr);
        double seconds = audio.Length / (double)sr;
        // One WSPR transmission is ≈ 110.6 s.
        Assert.InRange(seconds, 110.0, 111.5);
    }

    private static double Goertzel(float[] x, int start, int count, double freq, int sampleRate)
    {
        double w = 2.0 * Math.PI * freq / sampleRate;
        double cw = Math.Cos(w), coeff = 2.0 * cw;
        double s0, s1 = 0, s2 = 0;
        for (int n = 0; n < count; n++)
        {
            s0 = x[start + n] + coeff * s1 - s2;
            s2 = s1; s1 = s0;
        }
        return s1 * s1 + s2 * s2 - coeff * s1 * s2;
    }
}

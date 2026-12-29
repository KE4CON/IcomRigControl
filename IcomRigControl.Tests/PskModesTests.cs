using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using IcomRigControl.CivEngine;
using Xunit;

namespace IcomRigControl.Tests;

/// Every PSK mode, checked against what fldigi's own PSK code sends and reads (findings, 2026-12-29).
public class PskModesTests
{
    private const int Rate = 8000;
    private const string Text = "CQ DE KE4CON, 73! the quick brown fox ok?";

    public static IEnumerable<object[]> Names() => PskProfile.All.Select(p => new object[] { p.Name });

    /// Adds noise at a chosen strength of one symbol over the noise (Es/N0), with quiet noise around it.
    private static float[] WithNoise(float[] signal, PskProfile p, double strengthDb, int seed)
    {
        var random = new Random(seed);
        double power = signal.Average(s => (double)s * s);
        double level = Math.Sqrt(power / p.BaudRate / Math.Pow(10, strengthDb / 10) * Rate / 2);
        var all = new float[signal.Length + Rate];
        signal.CopyTo(all, Rate / 2 + seed * 37);
        for (int i = 0; i < all.Length; i++)
            all[i] += (float)(level * Math.Sqrt(-2 * Math.Log(1 - random.NextDouble())) * Math.Cos(2 * Math.PI * random.NextDouble()));
        return all;
    }

    [Fact]
    public void Names_CoverBothKindsAtEachSpeed()
    {
        Assert.Equal(new[] { "PSK31", "PSK63", "PSK125", "PSK250", "QPSK31", "QPSK63", "QPSK125", "QPSK250" },
            PskProfile.All.Select(p => p.Name));
        foreach (var p in PskProfile.All) Assert.Same(p, PskProfile.Find(p.Name));
        Assert.Same(PskProfile.Bpsk31, PskProfile.Find("nothing like this"));
    }

    [Theory]
    [MemberData(nameof(Names))]
    public void EveryLetterCopies_TheFirstOneToo(string name)
    {
        var p = PskProfile.Find(name);
        foreach (int idle in new[] { 0, 65, 66 }) // odd and even: an odd count used to cost the first letter
            Assert.Equal(Text, PskDecoder.Decode(PskModulator.Modulate(Text, p, Rate, idleBits: idle).Concat(new float[Rate]).ToArray(), p, Rate));
    }

    [Theory]
    [MemberData(nameof(Names))]
    public void CopiesThroughNoise(string name)
    {
        // At 11 dB the old receiver lost a third or more of the text in most modes.
        var p = PskProfile.Find(name);
        for (int seed = 1; seed <= 3; seed++)
            Assert.Contains("the quick brown fox", PskDecoder.Decode(WithNoise(PskModulator.Modulate(Text, p, Rate), p, 11, seed), p, Rate));
    }

    [Theory]
    [MemberData(nameof(Names))]
    public void PlainNoiseAndASteadyToneStayQuiet(string name)
    {
        var p = PskProfile.Find(name);
        var random = new Random(4);
        var noise = new float[Rate * 60];
        for (int i = 0; i < noise.Length; i++) noise[i] = (float)(random.NextDouble() - 0.5);
        Assert.InRange(PskDecoder.Decode(noise, p, Rate).Length, 0, 5);

        var tone = new float[Rate * 10];
        for (int i = 0; i < tone.Length; i++) tone[i] = (float)(0.5 * Math.Sin(2 * Math.PI * 1000 * i / Rate));
        Assert.Equal("", PskDecoder.Decode(tone, p, Rate));
    }

    [Theory]
    [InlineData("PSK31", 6)]
    [InlineData("PSK125", 18)]
    [InlineData("QPSK31", 3)]
    [InlineData("QPSK125", 12)]
    public void FollowsASignalOffCenter(string name, double hz)
    {
        var p = PskProfile.Find(name);
        foreach (double off in new[] { hz, -hz })
        {
            var decoder = new PskDecoder(p, Rate);
            string got = decoder.Feed(PskModulator.Modulate(Text, p with { CenterFrequencyHz = 1000 + off }, Rate));
            Assert.Contains("the quick brown fox", got);
            Assert.InRange(decoder.CarrierOffsetHz, off - 1, off + 1);
        }
    }

    [Fact]
    public void QpskCode_IsTheOneFldigiUses()
    {
        // fldigi (src/psk/psk.cxx): two parity bits with polynomials 0x17 and 0x19, sent as
        // 0 = 180, 3 = +90, 2 = 0 and 1 = -90 degrees on the normal sideband.
        int[] quadrant = { 2, 3, 0, 1 };
        for (int window = 0; window < 32; window++)
        {
            int pair = (BitOperations.PopCount((uint)(window & 0x17)) & 1) | (BitOperations.PopCount((uint)(window & 0x19)) & 1) << 1;
            Assert.Equal(quadrant[pair], PskConvolutionalCode.PhaseShift[window]);
        }
    }

    [Fact]
    public void Bpsk_EndsWithASteadyTone()
    {
        // How other programs know a BPSK message is over.
        var audio = PskModulator.Modulate("e", PskProfile.Bpsk31, Rate);
        var peaks = audio.TakeLast(Rate * 9 / 10).Chunk(80).Select(c => c.Max(Math.Abs));
        Assert.All(peaks, peak => Assert.InRange(peak, 0.5, 0.61));
    }

    /// A strong carrier 500 or 1000 Hz away, give or take a little, used to fold in as a false signal.
    [Theory]
    [InlineData(484.4)]
    [InlineData(515.6)]
    [InlineData(984.4)]
    [InlineData(1015.6)]
    public void AStrongSignalFurtherAway_DoesNotFoldIn(double apartHz)
    {
        var random = new Random(1);
        var audio = new float[10 * Rate];
        for (int i = 0; i < audio.Length; i++)
            audio[i] = (float)(0.3 * Math.Cos(2 * Math.PI * 900 * i / Rate) + 0.002 * (random.NextDouble() - 0.5));
        var reader = new PskDecoder(PskProfile.Bpsk31 with { CenterFrequencyHz = 900 + apartHz }, Rate);
        reader.Feed(audio);
        Assert.InRange(reader.SignalQuality, 0, 0.35); // where plain noise stays
        Assert.False(reader.HearsSignal);
    }
}

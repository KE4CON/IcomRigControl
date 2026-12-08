using System;
using IcomRigControl.CivEngine;
using Xunit;

namespace IcomRigControl.Tests;

/// <summary>
/// Verifies the RX audio DSP against the physics it claims, not just self-consistency: a
/// flat EQ passes audio through unchanged, a peaking boost/cut raises/lowers a tone at its
/// band, a notch kills a tone at its frequency while passing one far away, and the dominant
/// -tone finder locates a single tone and declines on noise/silence.
/// </summary>
public class RxAudioEqualizerTests
{
    private const int Fs = 44100;

    private static float[] Tone(double hz, int samples, double amp = 0.5)
    {
        var x = new float[samples];
        for (int i = 0; i < samples; i++) x[i] = (float)(amp * Math.Sin(2 * Math.PI * hz * i / Fs));
        return x;
    }

    // RMS of the steady tail (skip the filter's start-up transient).
    private static double RmsTail(float[] x)
    {
        int start = x.Length / 2;
        double sum = 0;
        for (int i = start; i < x.Length; i++) sum += (double)x[i] * x[i];
        return Math.Sqrt(sum / (x.Length - start));
    }

    [Fact]
    public void PeakingAtZeroDb_IsAPassthrough()
    {
        var q = new Biquad();
        q.SetPeaking(1000, Fs, 0, 1.0);
        float[] x = Tone(1000, 2000);
        foreach (float s in x)
            Assert.Equal(s, q.ProcessSample(s), 5);  // exact pass-through at 0 dB
    }

    [Fact]
    public void PeakingBoost_RaisesAToneAtTheBand_CutLowersIt()
    {
        double input = RmsTail(Tone(1000, 8000));

        var boost = new Biquad(); boost.SetPeaking(1000, Fs, 12, 1.0);
        var cut = new Biquad(); cut.SetPeaking(1000, Fs, -12, 1.0);
        float[] b = Tone(1000, 8000), c = Tone(1000, 8000);
        for (int i = 0; i < b.Length; i++) { b[i] = boost.ProcessSample(b[i]); c[i] = cut.ProcessSample(c[i]); }

        Assert.True(RmsTail(b) > input * 2.0, "a +12 dB boost should clearly raise the tone");
        Assert.True(RmsTail(c) < input * 0.5, "a −12 dB cut should clearly lower the tone");
    }

    [Fact]
    public void Notch_KillsAToneAtItsFrequency_ButPassesOneFarAway()
    {
        var atNotch = new Biquad(); atNotch.SetNotch(1500, Fs, 8);
        var away = new Biquad(); away.SetNotch(1500, Fs, 8);

        float[] on = Tone(1500, 8000), off = Tone(600, 8000);
        double offIn = RmsTail(Tone(600, 8000));
        for (int i = 0; i < on.Length; i++) { on[i] = atNotch.ProcessSample(on[i]); off[i] = away.ProcessSample(off[i]); }

        Assert.True(RmsTail(on) < 0.05, "a tone on the notch frequency should be deeply attenuated");
        Assert.True(RmsTail(off) > offIn * 0.8, "a tone well away from the notch should pass");
    }

    [Fact]
    public void Equalizer_Flat_PassesAudioEssentiallyUnchanged()
    {
        var eq = new RxAudioEqualizer(Fs);  // all bands 0 dB, notch off
        float[] x = Tone(1000, 4000), y = (float[])x.Clone();
        eq.Process(y);
        // Allow the tiny start transient; the steady tail should match.
        Assert.Equal(RmsTail(x), RmsTail(y), 3);
    }

    [Fact]
    public void Equalizer_NotchEnabled_RemovesTheWhistle()
    {
        var eq = new RxAudioEqualizer(Fs) { NotchHz = 1200, NotchEnabled = true };
        float[] y = Tone(1200, 8000);
        eq.Process(y);
        Assert.True(RmsTail(y) < 0.05);
    }

    [Fact]
    public void DominantTone_FindsASingleTone()
    {
        double? f = DominantTone.FindHz(Tone(1370, 8000), Fs, stepHz: 10);
        Assert.NotNull(f);
        Assert.InRange(f!.Value, 1360, 1380);
    }

    [Fact]
    public void DominantTone_DeclinesOnSilenceAndNoise()
    {
        Assert.Null(DominantTone.FindHz(new float[8000], Fs));

        var rng = new Random(1);
        var noise = new float[8000];
        for (int i = 0; i < noise.Length; i++) noise[i] = (float)(rng.NextDouble() * 2 - 1) * 0.3f;
        Assert.Null(DominantTone.FindHz(noise, Fs));
    }

    [Fact]
    public void Reset_ClearsFilterState()
    {
        var eq = new RxAudioEqualizer(Fs) { MidGainDb = 10 };
        eq.Process(Tone(1000, 2000));
        eq.Reset();
        // After reset, the first sample of a fresh zero buffer stays zero (no residual ring).
        float[] z = new float[10];
        eq.Process(z);
        Assert.All(z, s => Assert.Equal(0f, s, 6));
    }
}

using System;
using System.Collections.Generic;
using System.Linq;
using IcomRigControl.CivEngine;
using Xunit;

namespace IcomRigControl.Tests;

/// <summary>
/// The streaming Feld-Hell receiver: it measures per-pixel tone energy, AGC-normalizes it, and
/// streams out pixel intensities the display stacks into a raster. Feld-Hell has NO sync to
/// acquire and is a deliberately fuzzy mode, so the honest success bar is high pixel fidelity of
/// the recovered raster against the one transmitted (a real operator reads a legible picture, not
/// identical bits) — plus the strict invariant that feeding the same audio in small live-capture
/// chunks produces exactly the same pixel stream as one shot (the streaming bookkeeping). These
/// feed the modulator's own output back through the receiver, the mirror of the known-timing
/// round-trip in FeldHellTests.
/// </summary>
public class FeldHellReceiveTests
{
    private static int[] TxPixels(List<int> cols) => FeldHellModulator.ToPixels(cols);

    private static int[] RxPixels(IReadOnlyList<double> intensities, double threshold = 0.4) =>
        intensities.Select(v => v > threshold ? 1 : 0).ToArray();

    // Fraction of pixels that agree, over the overlapping length starting at the given offset in b.
    private static double MatchFraction(int[] a, int[] b, int bOffset = 0)
    {
        int n = Math.Min(a.Length, b.Length - bOffset);
        if (n <= 0) return 0;
        int ok = 0;
        for (int i = 0; i < n; i++) if (a[i] == b[bOffset + i]) ok++;
        return (double)ok / n;
    }

    [Theory]
    [InlineData("HELLO 73", 44100)]
    [InlineData("HELLO 73", 48000)]
    [InlineData("CQ de KE4CON", 44100)]
    public void Receiver_RecoversRaster_OneShot(string text, int sampleRate)
    {
        var profile = FeldHellProfile.Default;
        var mod = new FeldHellModulator(profile, idleColumns: 0);
        List<int> cols = mod.BuildColumns(text, withIdle: false);
        float[] audio = mod.ModulatePixels(TxPixels(cols), sampleRate);

        var rx = new FeldHellReceiver(profile, sampleRate);
        int[] recovered = RxPixels(rx.Feed(audio));

        Assert.True(MatchFraction(TxPixels(cols), recovered) >= 0.97,
            $"pixel fidelity too low: {MatchFraction(TxPixels(cols), recovered):P1}");
    }

    // The streaming bookkeeping must be exact: the same audio in 200 ms chunks (as a sound card
    // delivers it) yields the identical pixel stream to one shot — buffer trims must not shift the
    // pixel grid (the stream-absolute position guard).
    [Fact]
    public void Receiver_ChunkedEqualsOneShot()
    {
        const int fs = 44100;
        var profile = FeldHellProfile.Default;
        var mod = new FeldHellModulator(profile, idleColumns: 0);
        List<int> cols = mod.BuildColumns("CQ de KE4CON", withIdle: false);
        float[] audio = mod.ModulatePixels(TxPixels(cols), fs);

        int[] oneShot = RxPixels(new FeldHellReceiver(profile, fs).Feed(audio));

        var rx = new FeldHellReceiver(profile, fs);
        var all = new List<double>();
        int chunk = fs / 5; // 200 ms
        for (int i = 0; i < audio.Length; i += chunk)
        {
            int n = Math.Min(chunk, audio.Length - i);
            var part = new float[n];
            Array.Copy(audio, i, part, 0, n);
            all.AddRange(rx.Feed(part));
        }

        Assert.Equal(oneShot, RxPixels(all));
    }

    [Fact]
    public void Receiver_RecoversRaster_AfterLeadSilence()
    {
        const int fs = 44100;
        var profile = FeldHellProfile.Default;
        var mod = new FeldHellModulator(profile, idleColumns: 0);
        List<int> cols = mod.BuildColumns("HELLO 73", withIdle: false);
        float[] body = mod.ModulatePixels(TxPixels(cols), fs);

        // An integer number of pixels of lead silence so the pixel grid still aligns (there is no
        // column sync to recover; the display tolerates sub-pixel offset, but the test aligns here
        // so it can compare the recovered raster to the transmitted one pixel-for-pixel).
        int spp = (int)Math.Round(profile.SamplesPerPixel(fs));
        int leadPixels = 72;
        var audio = new float[leadPixels * spp + body.Length];
        Array.Copy(body, 0, audio, leadPixels * spp, body.Length);

        var rx = new FeldHellReceiver(profile, fs);
        int[] recovered = RxPixels(rx.Feed(audio));

        Assert.True(rx.SignalPresent, "a clear tone should read as signal present");
        Assert.True(MatchFraction(TxPixels(cols), recovered, leadPixels) >= 0.97,
            $"pixel fidelity after silence too low: {MatchFraction(TxPixels(cols), recovered, leadPixels):P1}");
    }

    [Fact]
    public void Receiver_OnSilence_ProducesNoLitColumns()
    {
        const int fs = 44100;
        var rx = new FeldHellReceiver(FeldHellProfile.Default, fs);
        var intensities = rx.Feed(new float[fs]); // 1 s of silence
        List<int> cols = FeldHellReceiver.ThresholdColumns(intensities);

        Assert.All(cols, c => Assert.Equal(0, c));
        Assert.False(rx.SignalPresent);
    }
}

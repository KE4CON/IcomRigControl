using System;
using System.Collections.Generic;
using System.Linq;
using IcomRigControl.CivEngine;
using Xunit;

namespace IcomRigControl.Tests;

/// The other Hell kinds. Speeds and tones are fldigi's (findings, 2026-12-29).
public class HellKindsTests
{
    private const int Rate = 8000;

    public static IEnumerable<object[]> Names() => HellSetting.All.Select(s => new object[] { s.Name });

    [Theory]
    [InlineData("Feld-Hell", 245, 0)]
    [InlineData("Slow Hell", 30.625, 0)]
    [InlineData("Hell X5", 1225, 0)]
    [InlineData("Hell X9", 2205, 0)]
    [InlineData("FSK Hell 245", 245, 122.5)]
    [InlineData("FSK Hell 105", 245, 55)]
    [InlineData("Hell 80", 490, 300)]
    public void SpeedAndTones_AreFldigis(string name, double pixelsPerSecond, double shift)
    {
        var kind = HellSetting.Find(name);
        Assert.Equal(name, kind.Name);
        Assert.Equal(pixelsPerSecond, Rate / new FeldHellProfile(1500, kind).SamplesPerPixel(Rate), 6);
        Assert.Equal(shift, kind.ShiftHz);
    }

    [Theory]
    [MemberData(nameof(Names))]
    public void ReceiverPaintsWhatTheSenderSent(string name)
    {
        var profile = new FeldHellProfile(1500, HellSetting.Find(name));
        var sender = new FeldHellModulator(profile);
        int[] sent = FeldHellModulator.ToPixels(sender.BuildColumns("CQ DE KE4CON 73", withIdle: true));
        float[] audio = sender.Modulate("CQ DE KE4CON 73", Rate).Concat(new float[Rate]).ToArray();

        var receiver = new FeldHellReceiver(profile, Rate);
        var got = new List<double>();
        foreach (var part in audio.Chunk(777)) got.AddRange(receiver.Feed(part));

        // The two-tone reader's filter makes its picture one pixel late; the display does not mind.
        int late = profile.Setting.ShiftHz > 0 ? 1 : 0;
        int wrong = sent.Where((pixel, i) => i > 28 && (got[i + late] > 0.5) != (pixel == 1)).Count();
        Assert.InRange(wrong, 0, sent.Length / 20);
    }

    [Theory]
    [InlineData("FSK Hell 245", 1561.25, 1438.75)]
    [InlineData("FSK Hell 105", 1527.5, 1472.5)]
    [InlineData("Hell 80", 1650, 1350)]
    public void TwoToneKinds_SendTheLowerToneForADot(string name, double gapHz, double dotHz)
    {
        var sender = new FeldHellModulator(new FeldHellProfile(1500, HellSetting.Find(name)));
        Assert.InRange(Pitch(sender.ModulatePixels(new int[400], Rate)), gapHz - 2, gapHz + 2);
        Assert.InRange(Pitch(sender.ModulatePixels(Enumerable.Repeat(1, 400).ToArray(), Rate)), dotHz - 2, dotHz + 2);
    }

    private static double Pitch(float[] audio) =>
        audio.Zip(audio.Skip(1)).Count(pair => pair.First < 0 && pair.Second >= 0) * (double)Rate / audio.Length;

    [Fact]
    public void AnUnknownSavedName_GivesFeldHell() => Assert.Same(HellSetting.FeldHell, HellSetting.Find("something else"));
}

using IcomRigControl.CivEngine;
using Xunit;

namespace IcomRigControl.Tests;

public class ThrobTests
{
    private const string Message = "CQ DE KE4CON, 73 OK?";

    /// Tone pairs sent by fldigi's own code (throb.cxx, built and run separately), two hex digits a symbol.
    [Theory]
    [InlineData("Throb1", "444444440218160388161288380245146716483716164512350844")]
    [InlineData("Throb4", "444444440218160388161288380245146716483716164512350844")]
    [InlineData("ThrobX2", "5a055a0516270517455a2345041659583a050803895a59237a5a")]
    public void Sender_MakesTheSameTonesAsFldigi(string mode, string expected) =>
        Assert.Equal(expected, string.Concat(ThrobProfile.Find(mode)!.TonePairs("CQ DE KE4CON, 73! OK?")
            .Select(t => $"{t.Low:x}{t.High:x}")));

    [Theory]
    [InlineData("Throb1", 0.0, 2.0)]
    [InlineData("Throb2", 0.3, 1.5)]
    [InlineData("Throb4", -1.6, 0.8)]
    [InlineData("ThrobX1", -0.4, 2.0)]
    [InlineData("ThrobX2", 1.0, 1.5)]
    [InlineData("ThrobX4", 0.0, 0.8)]
    public void Receiver_CopiesThroughNoiseAndOffTune(string mode, double offTones, double noise)
    {
        var profile = ThrobProfile.Find(mode)!;
        double offHz = offTones * profile.ToneSpacingHz, measured = double.NaN;
        var receiver = new ThrobReceiver(profile, ThrobProfile.BaseRate);
        string text = "";
        float[] audio = WithNoise((profile with { CenterHz = 1500 + offHz }).Modulate(Message, ThrobProfile.BaseRate), profile, noise);
        foreach (var part in audio.Chunk(1000))
        {
            text += receiver.Feed(part);
            if (receiver.IsCopying) measured = receiver.OffsetHz;
        }
        Assert.Contains(Message, text);
        Assert.InRange(measured, offHz - profile.ToneSpacingHz / 2, offHz + profile.ToneSpacingHz / 2);
    }

    [Theory]
    [InlineData("Throb4", 48000)]
    [InlineData("ThrobX4", 44100)]
    public void Receiver_CopiesAtSoundCardRates(string mode, int rate)
    {
        var profile = ThrobProfile.Find(mode)!;
        float[] audio = [.. profile.Modulate(Message, rate), .. new float[(int)((profile.TextDelaySeconds + 1) * rate)]];
        Assert.Contains(Message, Receive(profile, audio, rate));
    }

    [Theory]
    [InlineData("Throb4", "Rig: 50 W @ home-made dipole\r\nOK?", "RIG  50 W @ HOME-MADE DIPOLE\nOK?")]
    [InlineData("ThrobX4", "Rig: 50 W @ home-made dipole\r\nOK?", "RIG: 50 W @ HOME-MADE DIPOLE\nOK?")]
    public void KeepsLinesAndSigns_InCapitals(string mode, string sent, string expected)
    {
        var profile = ThrobProfile.Find(mode)!;
        Assert.Contains(expected, Receive(profile, WithNoise(profile.Modulate(sent, 8000), profile, 0.02), 8000));
    }

    [Theory]
    [InlineData("Throb2")]
    [InlineData("ThrobX2")]
    public void Receiver_StaysQuietOnSilenceAndNoise(string mode)
    {
        var profile = ThrobProfile.Find(mode)!;
        Assert.Equal("", Receive(profile, new float[8000 * 60], 8000));
        string stray = Receive(profile, WithNoise(new float[8000 * 120], profile, 0.1), 8000);
        Assert.True(stray.Length <= 3, $"Printed on noise: {stray}");
    }

    [Fact]
    public void Seconds_MatchesTheAudio_AndItNeverClips()
    {
        foreach (var profile in ThrobProfile.Modes)
        {
            float[] audio = profile.Modulate(Message, 8000);
            Assert.Equal(audio.Length / 8000.0, profile.Seconds(Message), 2);
            Assert.InRange(audio.Max(Math.Abs), 0.5f, 1f);
        }
        Assert.Throws<ArgumentException>(() => (ThrobProfile.Find("Throb2")! with { CenterHz = 300 }).Modulate("x"));
    }

    private static float[] WithNoise(float[] audio, ThrobProfile p, double level)
    {
        var random = new Random(7);
        var noisy = new float[audio.Length + (int)((p.TextDelaySeconds + 1) * ThrobProfile.BaseRate)];
        audio.CopyTo(noisy, ThrobProfile.BaseRate / 3);
        for (int i = 0; i < noisy.Length; i++)
            noisy[i] += (float)(level * Math.Sqrt(-2 * Math.Log(1 - random.NextDouble())) * Math.Cos(2 * Math.PI * random.NextDouble()));
        return noisy;
    }

    private static string Receive(ThrobProfile profile, float[] audio, int rate)
    {
        var receiver = new ThrobReceiver(profile, rate);
        return string.Concat(audio.Chunk(1024).Select(part => receiver.Feed(part)));
    }
}

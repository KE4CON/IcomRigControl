using IcomRigControl.CivEngine;
using Xunit;

namespace IcomRigControl.Tests;

/// DominoEX and THOR.
public class IfkTests
{
    private const string Message = "CQ de KE4CON 73!";

    /// Tone numbers made by fldigi's own encoders (dominoex.cxx and thor.cxx, built and run separately),
    /// two hex digits a tone.
    [Theory]
    [InlineData("DominoEX Micro", "080700040106020a090b0d080b0d030f020c020c110d000d01100008040b040d080c09111009111009111009111009")]
    [InlineData("DominoEX 11", "0807000401040310021104000807090b06090b010d000a000a0f0b100b110e10060209020b060a070a09060a070f0e070f0e070f0e070f0e07")]
    [InlineData("THOR Micro", "020406080a0c0e1000020406080a0c0e06080002100c0006000e10040207090b0e00110b060b0e0a0d070f080b0103050311060b0e0c01030908030205100e11020e1005010b0f041001040b090b100a01030103090010000a000f0908070a000f070b050b05100e0c110804")]
    [InlineData("THOR 16", "020406080a0c0e1000020406080a0c0e060800020c040608000a100c0804060c040a1008020c0800080c000a060e020f0507020a010d000b0d000704000b110410060c081005090f0d0f080e10030f030e0a080f080b010d0c0f010e110d0800020f0d0f0301080b110b0e060e060310080a100f07100c110e0d0701060d07")]
    public void Sender_MakesTheSameTonesAsFldigi(string mode, string expected) =>
        Assert.Equal(expected, string.Concat(IfkModulator.Tones(Message, IfkProfile.Find(mode)!).Select(t => t.ToString("x2"))));

    [Theory]
    [InlineData("DominoEX Micro", 0.0, 2.0)]
    [InlineData("DominoEX 4", 0.4, 2.0)]
    [InlineData("DominoEX 5", -1.0, 2.0)]
    [InlineData("DominoEX 8", 2.2, 1.5)]
    [InlineData("DominoEX 11", -2.6, 1.5)]
    [InlineData("DominoEX 16", 3.1, 1.0)]
    [InlineData("DominoEX 22", 0.6, 1.0)]
    [InlineData("DominoEX 44", 0.0, 0.5)]
    [InlineData("DominoEX 88", 1.3, 0.3)]
    [InlineData("THOR Micro", 0.0, 3.0)]
    [InlineData("THOR 4", 0.4, 3.0)]
    [InlineData("THOR 5", -1.0, 3.0)]
    [InlineData("THOR 8", 2.2, 2.5)]
    [InlineData("THOR 11", -2.6, 2.5)]
    [InlineData("THOR 16", 3.1, 1.7)]
    [InlineData("THOR 22", 0.6, 1.7)]
    public void Receiver_CopiesThroughNoiseAndOffTune(string mode, double offTones, double noise)
    {
        var profile = IfkProfile.Find(mode)!;
        double offHz = offTones * profile.ToneSpacingHz;
        float[] audio = (profile with { CenterHz = 1500 + offHz }).Modulate(Message, profile.BaseRate);
        Assert.Contains(Message, Receive(profile, WithNoise(audio, profile, noise), profile.BaseRate));
    }

    [Theory]
    [InlineData("DominoEX 11", 48000)]
    [InlineData("DominoEX 8", 44100)]
    [InlineData("THOR 22", 48000)]
    [InlineData("THOR 16", 44100)]
    public void Receiver_CopiesAtSoundCardRates(string mode, int rate)
    {
        var profile = IfkProfile.Find(mode)!;
        float[] audio = [.. profile.Modulate(Message, rate), .. new float[(int)((profile.TextDelaySeconds + 1) * rate)]];
        Assert.Contains(Message, Receive(profile, audio, rate));
    }

    [Theory]
    [InlineData("DominoEX 22")]
    [InlineData("THOR 22")]
    public void KeepsLinesAccentsAndBackspaces(string mode)
    {
        var profile = IfkProfile.Find(mode)!;
        string text = Receive(profile, WithNoise(profile.Modulate("José\r\n73 from\b\b\b\bde KE4CON", 11025), profile, 0.02), 11025);
        Assert.Contains("José\n73 from\b\b\b\bde KE4CON", text);
    }

    [Theory]
    [InlineData("DominoEX 11")]
    [InlineData("THOR 16")]
    public void Receiver_StaysQuietOnSilenceAndNoise(string mode)
    {
        var profile = IfkProfile.Find(mode)!;
        Assert.Equal("", Receive(profile, new float[profile.BaseRate * 60], profile.BaseRate));
        string stray = Receive(profile, WithNoise(new float[profile.BaseRate * 120], profile, 0.1), profile.BaseRate);
        Assert.True(stray.Length <= 3, $"Printed on noise: {stray}");
    }

    [Fact]
    public void Seconds_MatchesTheAudio_AndItNeverClips()
    {
        foreach (var profile in IfkProfile.DominoModes.Concat(IfkProfile.ThorModes))
        {
            float[] audio = profile.Modulate(Message, 8000);
            Assert.Equal(audio.Length / 8000.0, profile.Seconds(Message), 2);
            Assert.InRange(audio.Max(Math.Abs), 0.5f, 1f);
        }
        Assert.Throws<ArgumentException>(() => (IfkProfile.Find("THOR 16")! with { CenterHz = 300 }).Modulate("x"));
    }

    private static float[] WithNoise(float[] audio, IfkProfile p, double level)
    {
        var random = new Random(7);
        var noisy = new float[audio.Length + (int)((p.TextDelaySeconds + 1) * p.BaseRate)];
        audio.CopyTo(noisy, p.BaseRate / 3);
        for (int i = 0; i < noisy.Length; i++)
            noisy[i] += (float)(level * Math.Sqrt(-2 * Math.Log(1 - random.NextDouble())) * Math.Cos(2 * Math.PI * random.NextDouble()));
        return noisy;
    }

    private static string Receive(IfkProfile profile, float[] audio, int rate)
    {
        var receiver = new IfkReceiver(profile, rate);
        return string.Concat(audio.Chunk(1024).Select(part => receiver.Feed(part)));
    }
}

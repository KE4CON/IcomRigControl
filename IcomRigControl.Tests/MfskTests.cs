using IcomRigControl.CivEngine;
using IcomRigControl.Services;
using Xunit;

namespace IcomRigControl.Tests;

public class MfskTests
{
    private const string Message = "CQ de KE4CON 73!";

    /// Tone numbers made by fldigi's own encoder (mfsk.cxx, built and run separately), two hex digits a
    /// tone. They tie our sender to other programs rather than only to our own receiver.
    [Theory]
    [InlineData("MFSK4", "0000000000000000000000000000001f1f1f1f001f001f100f1700071000080713081a03061f1305120a0508001d07100108000702181b050b05031b130d0b1f01081c0e110d061217131d0e1d000708081711081e030f09040e05000600030203010200000100000000000000000000000000000000000000000000")]
    [InlineData("MFSK8", "0000000000000000000000000000001f1f1f1f001f001f100f1700071000080713081a03061f1305120a0508001d07100108000702181b050b05031b130d0b1f01081c0e110d061217131d0e1d000708081711081e030f09040e05000600030203010200000100000000000000000000000000000000000000000000")]
    [InlineData("MFSK16", "0000000000000000000000000000000000000f0000000f000f0f000f080f0f0807000807070007030b0c0f03030c070f020f010403030a0c0107010c0506060c0e08040e0904000b0000090d02030e0704010e05010e00060a00030108000b010b050a0e0c0809030a0007040002040307030200010201000103030002000100000001010000010000000000000000000000000000000000000000")]
    [InlineData("MFSK31", "000000000000000000000000000000000000000000000000070000070707000707070000000404030707040501050704040007010105020100010001010204000306000007030700030606060001050201020603010602030207040506010203020301070303000504000704030400070606030006070705000102010004040307000303020705040600000402010103030203010202000100000001000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000")]
    [InlineData("MFSK32", "0000000000000000000000000000000000000f0000000f000f0f000f080f0f0807000807070007030b0c0f03030c070f020f010403030a0c0107010c0506060c0e08040e0904000b0000090d02030e0704010e05010e00060a00030108000b010b050a0e0c0809030a0007040002040307030200010201000103030002000100000001010000010000000000000000000000000000000000000000")]
    [InlineData("MFSK64", "0000000000000000000000000000000000000000000000000000000000000f0000000f000f0f000f080f0f0807000807070007030b0c0f03030c070f020f010403030a0c0107010c0506060c0e08040e0904000b0000090d02030e0704010e05010e00060a00030108000b010b050a0e0c0809030a000704000204030703020001020100010303000200010000000101000001000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000")]
    [InlineData("MFSK128", "000000000000000000000000000000000000000000000000000000000000000000000000000f0f0f000f0f0f00000f00000f0f0f0f0f0000070f0800000f07000800070f07080700070f0f0b07000f03000c040704030b030c07070408070f0908030d05000e0d06030904090f0f070c0b01000f0307010f0c020b00050407010501000305010702010006040001040000030101000301030003010203030302000200010101000001010001000101000001000100000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000")]
    public void Sender_MakesTheSameTonesAsFldigi(string mode, string expected) =>
        Assert.Equal(expected, string.Concat(MfskModulator.Tones(Message, MfskProfile.Find(mode)).Select(t => t.ToString("x2"))));

    [Theory]
    [InlineData("MFSK4", 0.0, 1.0)]
    [InlineData("MFSK8", 0.4, 2.0)]
    [InlineData("MFSK11", -2.6, 1.5)]
    [InlineData("MFSK16", 0.0, 2.0)]
    [InlineData("MFSK16", 3.9, 1.0)]
    [InlineData("MFSK22", -0.6, 1.0)]
    [InlineData("MFSK31", 1.1, 0.7)]
    [InlineData("MFSK32", -3.5, 0.7)]
    [InlineData("MFSK64", 0.3, 0.3)]
    [InlineData("MFSK128", 0.0, 0.1)]
    public void Receiver_CopiesThroughNoiseAndOffTune(string mode, double offTones, double noise)
    {
        var profile = MfskProfile.Find(mode);
        double offHz = offTones * profile.ToneSpacingHz;
        var receiver = new MfskReceiver(profile, profile.BaseRate);
        string text = "";
        double measured = 0;
        foreach (var part in WithNoise((profile with { CenterHz = 1500 + offHz }).Modulate(Message, profile.BaseRate), profile, noise).Chunk(1000))
        {
            string more = receiver.Feed(part);
            if (more.Contains('4')) measured = receiver.OffsetHz;
            text += more;
        }
        Assert.Contains(Message, text);
        Assert.InRange(measured, offHz - profile.ToneSpacingHz / 2, offHz + profile.ToneSpacingHz / 2);
    }

    [Theory]
    [InlineData("MFSK16", 44100)]
    [InlineData("MFSK32", 48000)]
    [InlineData("MFSK22", 44100)]
    public void Receiver_CopiesAtSoundCardRates(string mode, int rate)
    {
        var profile = MfskProfile.Find(mode);
        float[] audio = [.. profile.Modulate(Message, rate), .. new float[(int)(profile.TextDelaySeconds * rate)]];
        Assert.Equal(Message, Receive(profile, audio, rate).Trim());
    }

    [Fact]
    public void Receiver_CopiesThroughASteadyCarrierInsideTheSignal()
    {
        var profile = MfskProfile.Find("MFSK16");
        float[] audio = WithNoise(profile.Modulate(Message, 8000), profile, 0.2);
        for (int i = 0; i < audio.Length; i++) audio[i] += (float)(0.5 * Math.Cos(2 * Math.PI * 1476.5 * i / 8000));
        Assert.Contains(Message, Receive(profile, audio, 8000));
    }

    [Fact]
    public void KeepsLinesAccentsAndBackspaces()
    {
        var profile = MfskProfile.Find("MFSK32");
        string text = Receive(profile, WithNoise(profile.Modulate("José\r\n73 from\b\b\b\bde KE4CON", 8000), profile, 0.02), 8000);
        Assert.Contains("José\n73 from\b\b\b\bde KE4CON", text);
    }

    [Theory]
    [InlineData("MFSK16")]
    [InlineData("MFSK31")]
    [InlineData("MFSK8")]
    public void Receiver_StaysQuietOnSilenceAndNoise(string mode)
    {
        var profile = MfskProfile.Find(mode);
        Assert.Equal("", Receive(profile, new float[8000 * 60], 8000));
        string stray = Receive(profile, WithNoise(new float[8000 * 120], profile, 0.1), 8000);
        Assert.True(stray.Length <= 3, $"Printed on noise: {stray}");
    }

    [Fact]
    public void Seconds_MatchesTheAudio_AndItNeverClips()
    {
        foreach (var profile in MfskProfile.Modes)
        {
            float[] audio = profile.Modulate(Message, 8000);
            Assert.Equal(audio.Length / 8000.0, profile.Seconds(Message), 2);
            Assert.InRange(audio.Max(Math.Abs), 0.5f, 1f);
        }
        Assert.Throws<ArgumentException>(() => (MfskProfile.Find("MFSK16") with { CenterHz = 300 }).Modulate("x"));
    }

    [Fact]
    public void TextModes_FindEveryModeByItsName()
    {
        Assert.Equal(68, TextModes.All.Count);
        Assert.Equal(68, TextModes.All.Select(m => m.Name).Distinct().Count());
        foreach (var mode in TextModes.All) Assert.Equal(mode, TextModes.Find(mode.Name));
        foreach (string family in TextModes.Families) Assert.Equal(family, TextModes.Find(TextModes.UsualIn(family)).Family);
        Assert.Equal(TextModes.Default, TextModes.Find("no such mode").Name);
        Assert.Equal(2000, TextModes.Find("MFSK16", 5000).CenterHz);
    }

    private static float[] WithNoise(float[] audio, MfskProfile p, double level)
    {
        var random = new Random(7);
        var noisy = new float[audio.Length + (int)((p.TextDelaySeconds + 1) * p.BaseRate)];
        audio.CopyTo(noisy, p.BaseRate / 3);
        for (int i = 0; i < noisy.Length; i++)
            noisy[i] += (float)(level * Math.Sqrt(-2 * Math.Log(1 - random.NextDouble())) * Math.Cos(2 * Math.PI * random.NextDouble()));
        return noisy;
    }

    private static string Receive(MfskProfile profile, float[] audio, int rate)
    {
        var receiver = new MfskReceiver(profile, rate);
        return string.Concat(audio.Chunk(1024).Select(part => receiver.Feed(part)));
    }
}

using System;
using IcomRigControl.Services;
using Xunit;

namespace IcomRigControl.Tests;

/// <summary>
/// SpeechPhrases is pure string formatting (the testable half of voice announcements;
/// the actual TTS lives behind ISpeechService and can't run in CI). These pin the
/// spoken forms of frequency, mode, S-meter, and the alerts.
/// </summary>
public class SpeechPhrasesTests
{
    [Theory]
    [InlineData(14_074_000L, "14.074 megahertz")]
    [InlineData(14_000_000L, "14 megahertz")]           // whole MHz
    [InlineData(146_520_000L, "146.52 megahertz")]      // trailing zero trimmed from .520
    [InlineData(7_074_000L, "7.074 megahertz")]
    public void Frequency_SpeaksMegahertz(long hz, string expected) =>
        Assert.Equal(expected, SpeechPhrases.Frequency(hz));

    [Theory]
    [InlineData("USB", "upper sideband")]
    [InlineData("LSB", "lower sideband")]
    [InlineData("CW", "C W")]
    [InlineData("FM", "F M")]
    [InlineData("FT8", "F T 8")]        // unknown mode spelled out
    public void Mode_ExpandsOrSpellsOut(string mode, string expected) =>
        Assert.Equal(expected, SpeechPhrases.Mode(mode));

    [Fact]
    public void Mode_NullOrBlank_IsUnknown() =>
        Assert.Equal("unknown mode", SpeechPhrases.Mode(null));

    [Fact]
    public void FrequencyAndMode_Combines() =>
        Assert.Equal("14.074 megahertz, upper sideband",
            SpeechPhrases.FrequencyAndMode(14_074_000L, "USB"));

    [Theory]
    [InlineData(0, -120.0, "no signal")]
    [InlineData(5, -100.0, "S 5")]
    [InlineData(9, -70.0, "S 9")]           // over S9 but < 10 dB over -> just S 9
    [InlineData(9, -60.0, "S 9 plus 13")]   // 13 dB over the S9 reference (-73 dBm)
    public void SMeter_SpeaksSignal(int s, double dbm, string expected) =>
        Assert.Equal(expected, SpeechPhrases.SMeter(s, dbm));

    [Fact]
    public void NewEntity_SpellsTheCallsign()
    {
        string phrase = SpeechPhrases.NewEntity("Germany", "DL1ABC");
        Assert.StartsWith("New one. Germany.", phrase);
        Assert.Contains("D L 1 A B C", phrase);
    }

    [Fact]
    public void IdReminder_MentionsIdentify() =>
        Assert.Contains("Identify", SpeechPhrases.IdReminder());

    [Fact]
    public void SwrTrip_IncludesRatioAndInhibit()
    {
        string phrase = SpeechPhrases.SwrTrip(3.0);
        Assert.Contains("3.0 to one", phrase);
        Assert.Contains("inhibited", phrase);
    }
}

/// <summary>
/// The TTS factory picks the right per-platform backend (the speaking itself can't run
/// in CI, like the NAudio audio tests). Backends are internal, so assert by type name.
/// </summary>
public class SpeechServiceFactoryTests
{
    [Fact]
    public void Create_ReturnsPlatformBackend()
    {
        ISpeechService svc = SpeechServiceFactory.Create();
        string name = svc.GetType().Name;
        if (OperatingSystem.IsWindows()) Assert.Equal("WindowsSpeechService", name);
        else if (OperatingSystem.IsMacOS()) Assert.Equal("MacSpeechService", name);
        else Assert.Equal("LinuxSpeechService", name);
    }

    [Fact]
    public async System.Threading.Tasks.Task SpeakAsync_EmptyText_IsNoOpAndNeverThrows()
    {
        ISpeechService svc = SpeechServiceFactory.Create();
        // Empty text must return immediately without launching anything or throwing,
        // regardless of whether a TTS engine is present.
        await svc.SpeakAsync("");
        await svc.SpeakAsync("   ");
    }
}

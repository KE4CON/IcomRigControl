using System.Collections.Generic;
using System.Linq;
using IcomRigControl.Services;
using Xunit;

namespace IcomRigControl.Tests;

/// <summary>
/// Pure tests for the operating-profile helpers (naming, frequency parse/format,
/// description, starter presets). No radio or settings I/O. Not in the SerialIo collection.
/// </summary>
public class OperatingProfilesTests
{
    [Fact]
    public void MakeUniqueName_ReturnsDesired_WhenFree()
        => Assert.Equal("20m FT8", OperatingProfiles.MakeUniqueName(new[] { "40m SSB" }, "20m FT8"));

    [Fact]
    public void MakeUniqueName_AppendsCounter_WhenTaken_CaseInsensitive()
    {
        var existing = new[] { "20m FT8", "20m FT8 (2)" };
        // Uniqueness is case-insensitive, but the user's typed casing is preserved.
        Assert.Equal("20M FT8 (3)", OperatingProfiles.MakeUniqueName(existing, "20M FT8"));
    }

    [Fact]
    public void MakeUniqueName_BlankBecomesProfile()
        => Assert.Equal("Profile", OperatingProfiles.MakeUniqueName(System.Array.Empty<string>(), "   "));

    [Theory]
    [InlineData(14_074_000, "14.074.000")]
    [InlineData(7_030_000, "7.030.000")]
    [InlineData(146_520_000, "146.520.000")]
    public void FormatFrequency_GroupsAsMhz(long hz, string expected)
        => Assert.Equal(expected, OperatingProfiles.FormatFrequency(hz));

    [Theory]
    [InlineData("14.074", 14_074_000)]          // single-dot MHz
    [InlineData("14.074.000", 14_074_000)]      // dotted group form
    [InlineData("146.52", 146_520_000)]         // 2m MHz (single dot)
    [InlineData("14074000", 14_074_000)]        // plain integer, no dot → hertz
    public void ParseFrequencyHz_ReadsCommonForms(string text, long expected)
        => Assert.Equal(expected, OperatingProfiles.ParseFrequencyHz(text));

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("abc")]
    public void ParseFrequencyHz_ReturnsNull_OnJunk(string text)
        => Assert.Null(OperatingProfiles.ParseFrequencyHz(text));

    [Fact]
    public void Describe_IncludesFreqMode_AndFilterAndNoteWhenPresent()
    {
        var p = new OperatingProfile("x", 14_074_000, "USB", 2, "DX");
        string d = OperatingProfiles.Describe(p);
        Assert.Contains("14.074.000", d);
        Assert.Contains("USB", d);
        Assert.Contains("FIL2", d);
        Assert.Contains("DX", d);
    }

    [Fact]
    public void Describe_OmitsFilter_WhenZero()
    {
        var p = new OperatingProfile("x", 14_074_000, "USB", 0, "");
        Assert.DoesNotContain("FIL", OperatingProfiles.Describe(p));
    }

    [Fact]
    public void StarterFt8Presets_AreTheGroundedDialFrequencies_USB()
    {
        var presets = OperatingProfiles.StarterFt8Presets();
        // Grounded conventional FT8 dial frequencies (USB).
        Assert.Contains(presets, p => p.FrequencyHz == 7_074_000 && p.Mode == "USB");
        Assert.Contains(presets, p => p.FrequencyHz == 14_074_000 && p.Mode == "USB");
        Assert.Contains(presets, p => p.FrequencyHz == 21_074_000 && p.Mode == "USB");
        Assert.Contains(presets, p => p.FrequencyHz == 28_074_000 && p.Mode == "USB");
        Assert.All(presets, p => Assert.Equal("USB", p.Mode));
    }

    [Fact]
    public void Profile_PersistsThroughAppSettingsRoundTrip()
    {
        // A positional record must survive System.Text.Json round-trip like ScheduledTask does.
        var settings = new AppSettings
        {
            OperatingProfiles = new List<OperatingProfile>
            {
                new("20m FT8", 14_074_000, "USB", 0, "FT8 dial frequency"),
                new("40m SSB", 7_200_000, "LSB", 2, ""),
            }
        };
        string json = System.Text.Json.JsonSerializer.Serialize(settings);
        var back = System.Text.Json.JsonSerializer.Deserialize<AppSettings>(json)!;

        Assert.Equal(2, back.OperatingProfiles.Count);
        Assert.Equal("20m FT8", back.OperatingProfiles[0].Name);
        Assert.Equal(7_200_000, back.OperatingProfiles[1].FrequencyHz);
        Assert.Equal(2, back.OperatingProfiles[1].FilterNumber);
    }
}

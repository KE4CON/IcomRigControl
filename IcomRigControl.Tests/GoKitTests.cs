using System.Linq;
using IcomRigControl.Services;
using Xunit;

namespace IcomRigControl.Tests;

public class GoKitTests
{
    private static GoKitBank SampleBank()
    {
        var b = new GoKitBank("County ARES", "2m/70cm nets, Tue 1900 local");
        b.Channels.Add(new GoKitChannel("2m Calling", 146_520_000, "FM", null, "national simplex"));
        b.Channels.Add(new GoKitChannel("W9XYZ Repeater", 146_940_000, "FM", 100.0, "county EOC"));
        b.Channels.Add(new GoKitChannel("40m NTS", 7_243_000, "LSB", null, "state net"));
        return b;
    }

    [Fact]
    public void DescribeChannel_ShowsFrequencyModeToneAndNote()
    {
        var d = GoKit.DescribeChannel(new GoKitChannel("W9XYZ", 146_940_000, "FM", 100.0, "county EOC"));
        Assert.Contains("146.940.000 MHz", d);
        Assert.Contains("FM", d);
        Assert.Contains("PL 100.0", d);
        Assert.Contains("county EOC", d);
    }

    [Fact]
    public void DescribeChannel_OmitsToneWhenAbsent()
    {
        var d = GoKit.DescribeChannel(new GoKitChannel("Simplex", 146_520_000, "FM"));
        Assert.DoesNotContain("PL", d);
    }

    [Fact]
    public void ToText_ListsBankNameNotesAndEveryChannel()
    {
        string t = GoKit.ToText(SampleBank());
        Assert.Contains("GO-KIT BANK: County ARES", t);
        Assert.Contains("2m/70cm nets", t);
        Assert.Contains("2m Calling", t);
        Assert.Contains("W9XYZ Repeater", t);
        Assert.Contains("PL 100.0", t);
        Assert.Contains("40m NTS", t);
        Assert.Contains("3 channel(s)", t);
    }

    [Fact]
    public void ToCsv_QuotesAndHasRowPerChannel()
    {
        var b = new GoKitBank("Field Day, 2026", "notes with, comma");
        b.Channels.Add(new GoKitChannel("GOTA", 14_285_000, "USB", null, "say \"CQ\""));
        string csv = GoKit.ToCsv(b);
        Assert.Contains("\"Field Day, 2026\"", csv);
        Assert.Contains("\"notes with, comma\"", csv);
        Assert.Contains("\"say \"\"CQ\"\"\"", csv);
        Assert.Contains(csv.Split("\r\n").First(), csv);
        Assert.Contains("GOTA", csv);
    }

    [Fact]
    public void Json_RoundTripsBankWithChannels()
    {
        var original = SampleBank();
        string json = GoKit.ToJson(original);
        var back = GoKit.FromJson(json);

        Assert.NotNull(back);
        Assert.Equal("County ARES", back!.Name);
        Assert.Equal("2m/70cm nets, Tue 1900 local", back.Notes);
        Assert.Equal(3, back.Channels.Count);
        Assert.Equal(146_940_000, back.Channels[1].FrequencyHz);
        Assert.Equal(100.0, back.Channels[1].ToneHz);
        Assert.Equal("40m NTS", back.Channels[2].Name);
    }

    [Fact]
    public void FromJson_ReturnsNull_OnGarbageOrEmpty()
    {
        Assert.Null(GoKit.FromJson(null));
        Assert.Null(GoKit.FromJson(""));
        Assert.Null(GoKit.FromJson("not json at all"));
        Assert.Null(GoKit.FromJson("{}"));                 // no name, no channels
    }

    [Fact]
    public void FromJson_AcceptsBankWithNoChannels_WhenNamed()
    {
        var back = GoKit.FromJson("{\"Name\":\"Empty Kit\"}");
        Assert.NotNull(back);
        Assert.Equal("Empty Kit", back!.Name);
        Assert.Empty(back.Channels);
    }

    [Fact]
    public void ReusesOperatingProfileHelpers_ForNamingAndParsing()
    {
        // unique naming and frequency parsing are shared with Operating Profiles
        Assert.Equal("County ARES (2)",
            OperatingProfiles.MakeUniqueName(new[] { "County ARES" }, "County ARES"));
        Assert.Equal(146_520_000, OperatingProfiles.ParseFrequencyHz("146.520000"));
    }
}

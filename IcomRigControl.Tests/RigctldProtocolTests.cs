using System;
using System.Linq;
using IcomRigControl.RigModel;
using IcomRigControl.Services;
using Xunit;

namespace IcomRigControl.Tests;

public class RigctldProtocolTests
{
    [Theory]
    [InlineData("USB", "USB")]
    [InlineData("LSB", "LSB")]
    [InlineData("CW", "CW")]
    [InlineData("CWR", "CW-R")]
    [InlineData("RTTY", "RTTY")]
    [InlineData("RTTYR", "RTTY-R")]
    [InlineData("AM", "AM")]
    [InlineData("FM", "FM")]
    [InlineData("PKTUSB", "USB")] // data variant collapses to its sideband
    [InlineData("PKTLSB", "LSB")]
    [InlineData("PKTFM", "FM")]
    [InlineData("usb", "USB")]    // case-insensitive
    public void HamlibToLocalMode_MapsKnownTokens(string token, string expected)
        => Assert.Equal(expected, RigctldProtocol.HamlibToLocalMode(token));

    [Fact]
    public void HamlibToLocalMode_ReturnsNullForUnknown()
        => Assert.Null(RigctldProtocol.HamlibToLocalMode("FT8"));

    [Theory]
    [InlineData("USB", "USB")]
    [InlineData("CW-R", "CWR")]
    [InlineData("RTTY-R", "RTTYR")]
    [InlineData("FM", "FM")]
    [InlineData("DV", "USB")] // DV has no rigctl token; report USB
    public void LocalToHamlibMode_MapsBack(string local, string expected)
        => Assert.Equal(expected, RigctldProtocol.LocalToHamlibMode(local));

    [Fact]
    public void DumpState_HasExpectedHeaderAndTerminators()
    {
        string s = RigctldProtocol.BuildDumpState(RadioModel.IC7300);
        var lines = s.Split('\n');

        // Header: protocol version, model, ITU region (always 0).
        Assert.Equal("1", lines[0]); // ProtocolVersion
        Assert.Equal("1", lines[1]); // model (informational)
        Assert.Equal("0", lines[2]); // ITU region

        // The rx and tx range lists are each closed by the 7-field terminator.
        Assert.Equal(2, lines.Count(l => l == "0 0 0 0 0 0 0"));
        // Tuning-steps and filters lists each close with "0 0".
        Assert.Equal(2, lines.Count(l => l == "0 0"));

        // The block ends with the six has_(get|set)_(func|level|parm) masks.
        var tail = lines.Where(l => l.Length > 0).TakeLast(6).ToArray();
        Assert.All(tail, l => Assert.Equal("0x0", l));
    }

    [Fact]
    public void DumpState_RxRangeCoversTheRadiosWholeSpan()
    {
        string s = RigctldProtocol.BuildDumpState(RadioModel.IC7300);
        (long min, long max) = BandPlan.CoverageHz(RadioModel.IC7300);
        // The first range row (line index 3) is the single RX span row.
        string rxRow = s.Split('\n')[3];
        Assert.StartsWith($"{min} {max} ", rxRow);
    }

    [Fact]
    public void DumpState_IC705_AdvertisesMoreTxBandsThan7300()
    {
        int Tx(RadioModel m) => BandPlan.ForModel(m).Count();
        Assert.True(Tx(RadioModel.IC705) > Tx(RadioModel.IC7300),
            "the IC-705 adds 2m/70cm, so it must advertise more TX ranges");
    }
}

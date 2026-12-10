using IcomRigControl.CivEngine;
using Xunit;

namespace IcomRigControl.Tests;

public class ScopeFrameBuilderTests
{
    [Fact]
    public void ScopeOn_SendsCorrectCommand()
    {
        var builder = new CivFrameBuilder(CivCommands.Addr7300);
        var frame = builder.SetScopeOn(true);

        Assert.Equal(CivCommands.ScopeControl, frame[4]);
        Assert.Equal(0x10, frame[5]);
        Assert.Equal(0x01, frame[6]);
        Assert.Equal(0xFD, frame[^1]);
    }

    [Fact]
    public void ScopeOff_SendsCorrectCommand()
    {
        var builder = new CivFrameBuilder(CivCommands.Addr7300);
        var frame = builder.SetScopeOn(false);

        Assert.Equal(0x00, frame[6]);
    }

    [Fact]
    public void SetWaveformOutput_SendsCorrectCommand()
    {
        var builder = new CivFrameBuilder(CivCommands.Addr7300);
        var frame = builder.SetWaveformOutput(true);

        Assert.Equal(CivCommands.ScopeControl, frame[4]);
        Assert.Equal(0x11, frame[5]);
        Assert.Equal(0x01, frame[6]);
    }

    [Fact]
    public void SetScopeSpan_EncodesHalfSpanAsBcd()
    {
        var builder = new CivFrameBuilder(CivCommands.Addr7300);
        // ±50 kHz half-span -> 27 15 00 00 00 05 00 00 (6-byte field: 0x00 pad +
        // 5-byte little-endian frequency BCD; grounded, IC-705 CI-V ref p.28)
        var frame = builder.SetScopeSpan(50_000);

        Assert.Equal(
            new byte[] { 0xFE, 0xFE, 0x94, 0xE0, 0x27, 0x15, 0x00, 0x00, 0x00, 0x05, 0x00, 0x00, 0xFD },
            frame);
    }

    [Fact]
    public void SetScopeSpan_SnapsNonStandardValueDownToNearestStep()
    {
        var builder = new CivFrameBuilder(CivCommands.Addr7300);
        // 30 kHz is not a selectable step; snaps down to ±25 kHz -> 00 00 50 02 00 00.
        var frame = builder.SetScopeSpan(30_000);

        Assert.Equal(
            new byte[] { 0xFE, 0xFE, 0x94, 0xE0, 0x27, 0x15, 0x00, 0x00, 0x50, 0x02, 0x00, 0x00, 0xFD },
            frame);
    }

    [Fact]
    public void ReadScopeSpan_SendsCommand2715WithNoData()
    {
        var builder = new CivFrameBuilder(CivCommands.Addr7300);
        var frame = builder.ReadScopeSpan();

        Assert.Equal(new byte[] { 0xFE, 0xFE, 0x94, 0xE0, 0x27, 0x15, 0xFD }, frame);
    }

    [Theory]
    [InlineData(2_500, 2_500)]
    [InlineData(1_000, 2_500)]   // below the smallest step -> smallest step
    [InlineData(30_000, 25_000)] // between steps -> nearest at/below
    [InlineData(600_000, 500_000)]
    public void SnapScopeSpan_PicksNearestSelectableStepAtOrBelow(long input, long expected)
    {
        Assert.Equal(expected, CivFrameBuilder.SnapScopeSpan(input));
    }

    [Fact]
    public void ReadWaveformData_SendsCorrectCommand()
    {
        var builder = new CivFrameBuilder(CivCommands.Addr7300);
        var frame = builder.ReadWaveformData();

        Assert.Equal(CivCommands.ScopeControl, frame[4]);
        Assert.Equal(0x00, frame[5]);
        Assert.Equal(0xFD, frame[^1]);
    }

    // Command 27 14 is a TWO-byte field (0000=CENTER, 0001=FIX) per the IC-705/
    // IC-7300 CI-V command table — a one-byte field (the old bug) is not legal.
    [Fact]
    public void SetScopeMode_Center_SendsTwoByteField()
    {
        var builder = new CivFrameBuilder(CivCommands.Addr7300);
        var frame = builder.SetScopeMode(ScopeDisplayMode.Center);
        Assert.Equal(
            new byte[] { 0xFE, 0xFE, 0x94, 0xE0, 0x27, 0x14, 0x00, 0x00, 0xFD }, frame);
    }

    [Fact]
    public void SetScopeMode_Fixed_SendsTwoByteField()
    {
        var builder = new CivFrameBuilder(CivCommands.Addr7300);
        var frame = builder.SetScopeMode(ScopeDisplayMode.Fixed);
        Assert.Equal(
            new byte[] { 0xFE, 0xFE, 0x94, 0xE0, 0x27, 0x14, 0x00, 0x01, 0xFD }, frame);
    }

    [Fact]
    public void ReadScopeMode_SendsCommand2714WithNoData()
    {
        var builder = new CivFrameBuilder(CivCommands.Addr7300);
        Assert.Equal(new byte[] { 0xFE, 0xFE, 0x94, 0xE0, 0x27, 0x14, 0xFD }, builder.ReadScopeMode());
    }

    // Command 27 19 reference level: the 4-byte field (see BcdCodec). +12.5 dB ->
    // 00 12 50 00.
    [Fact]
    public void SetScopeRefLevel_EncodesFourByteField()
    {
        var builder = new CivFrameBuilder(CivCommands.Addr7300);
        var frame = builder.SetScopeRefLevel(12.5);
        Assert.Equal(
            new byte[] { 0xFE, 0xFE, 0x94, 0xE0, 0x27, 0x19, 0x00, 0x12, 0x50, 0x00, 0xFD }, frame);
    }

    [Fact]
    public void ReadScopeRefLevel_SendsCommand2719WithNoData()
    {
        var builder = new CivFrameBuilder(CivCommands.Addr7300);
        Assert.Equal(new byte[] { 0xFE, 0xFE, 0x94, 0xE0, 0x27, 0x19, 0xFD }, builder.ReadScopeRefLevel());
    }

    // Command 27 16 Fixed edge number: 2-byte field 0001~0003.
    [Fact]
    public void SetFixedEdgeNumber_SendsTwoByteField()
    {
        var builder = new CivFrameBuilder(CivCommands.Addr7300);
        var frame = builder.SetFixedEdgeNumber(2);
        Assert.Equal(
            new byte[] { 0xFE, 0xFE, 0x94, 0xE0, 0x27, 0x16, 0x00, 0x02, 0xFD }, frame);
    }

    [Fact]
    public void SetFixedEdgeNumber_ClampsToOneThroughFour()
    {
        // All three radios store FOUR fixed-edge sets (01~04), per the CI-V references.
        var builder = new CivFrameBuilder(CivCommands.Addr7300);
        Assert.Equal(0x01, builder.SetFixedEdgeNumber(0)[7]);
        Assert.Equal(0x04, builder.SetFixedEdgeNumber(9)[7]);
    }
}
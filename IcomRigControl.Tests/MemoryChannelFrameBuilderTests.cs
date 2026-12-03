using IcomRigControl.CivEngine;
using Xunit;

namespace IcomRigControl.Tests;

public class MemoryChannelFrameBuilderTests
{
    [Fact]
    public void SelectMemoryChannel_Channel5_EncodesAsSingleDigitBcd()
    {
        var builder = new CivFrameBuilder(CivCommands.Addr7300);
        var frame = builder.SelectMemoryChannel(5);

        // FE FE 94 E0 08 00 05 FD
        Assert.Equal(0xFE, frame[0]);
        Assert.Equal(CivCommands.SelectMemory, frame[4]);
        Assert.Equal(0x00, frame[5]);
        Assert.Equal(0x05, frame[6]);
        Assert.Equal(0xFD, frame[^1]);
    }

    [Fact]
    public void SelectMemoryChannel_Channel42_EncodesAsTwoDigitBcd()
    {
        var builder = new CivFrameBuilder(CivCommands.Addr7300);
        var frame = builder.SelectMemoryChannel(42);

        Assert.Equal(0x42, frame[6]);
    }

    [Fact]
    public void SelectMemoryChannel_Channel99_EncodesCorrectly()
    {
        var builder = new CivFrameBuilder(CivCommands.Addr7300);
        var frame = builder.SelectMemoryChannel(99);

        Assert.Equal(0x99, frame[6]);
    }

    [Fact]
    public void SwitchToMemoryMode_SendsCorrectCommand()
    {
        var builder = new CivFrameBuilder(CivCommands.Addr7300);
        var frame = builder.SwitchToMemoryMode();

        // FE FE 94 E0 08 FD  (no subcommand, no data)
        Assert.Equal(CivCommands.SelectMemory, frame[4]);
        Assert.Equal(0xFD, frame[^1]);
        Assert.Equal(6, frame.Length);
    }

    [Fact]
    public void ReadMemoryContent_SendsCorrectCommand()
    {
        var builder = new CivFrameBuilder(CivCommands.Addr7300);
        var frame = builder.ReadMemoryContent();

        Assert.Equal(CivCommands.MemorySetMenu, frame[4]);
        Assert.Equal(0x00, frame[5]);
        Assert.Equal(0xFD, frame[^1]);
    }

    // ── Repeater tone / tone squelch / split ─────────────────────────────────
    // Tone-frequency BCD values below are the ones the official IC-705 CI-V
    // reference documents (00 fixed digits, then 100/10 Hz digits, then 1/0.1 Hz).

    [Theory]
    [InlineData(88.5, 0x00, 0x08, 0x85)]
    [InlineData(100.0, 0x00, 0x10, 0x00)]
    [InlineData(156.7, 0x00, 0x15, 0x67)]
    [InlineData(67.0, 0x00, 0x06, 0x70)]
    [InlineData(254.1, 0x00, 0x25, 0x41)]
    public void EncodeCtcssTone_MatchesIcomBcd(double hz, byte b0, byte b1, byte b2)
    {
        var bytes = BcdCodec.EncodeCtcssTone(hz);
        Assert.Equal(new byte[] { b0, b1, b2 }, bytes);
    }

    [Theory]
    [InlineData(88.5)]
    [InlineData(100.0)]
    [InlineData(156.7)]
    [InlineData(67.0)]
    [InlineData(254.1)]
    public void CtcssTone_RoundTrips(double hz)
    {
        var bytes = BcdCodec.EncodeCtcssTone(hz);
        Assert.Equal(hz, BcdCodec.DecodeCtcssTone(bytes), 1); // to 0.1 Hz
    }

    [Fact]
    public void SetRepeaterToneFrequency_BuildsCommand1B00WithToneBcd()
    {
        var builder = new CivFrameBuilder(CivCommands.Addr705);
        var frame = builder.SetRepeaterToneFrequency(156.7);

        // FE FE A4 E0 1B 00 00 15 67 FD
        Assert.Equal(CivCommands.ToneFrequency, frame[4]);
        Assert.Equal(CivCommands.ToneRepeater, frame[5]);
        Assert.Equal(new byte[] { 0x00, 0x15, 0x67 }, new[] { frame[6], frame[7], frame[8] });
        Assert.Equal(0xFD, frame[^1]);
    }

    [Fact]
    public void SetToneSquelchFrequency_BuildsCommand1B01WithToneBcd()
    {
        var builder = new CivFrameBuilder(CivCommands.Addr705);
        var frame = builder.SetToneSquelchFrequency(88.5);

        Assert.Equal(CivCommands.ToneFrequency, frame[4]);
        Assert.Equal(CivCommands.ToneSquelch, frame[5]);
        Assert.Equal(new byte[] { 0x00, 0x08, 0x85 }, new[] { frame[6], frame[7], frame[8] });
    }

    [Theory]
    [InlineData(true, 0x01)]
    [InlineData(false, 0x00)]
    public void SetRepeaterTone_BuildsCommand1642(bool on, byte expected)
    {
        var builder = new CivFrameBuilder(CivCommands.Addr705);
        var frame = builder.SetRepeaterTone(on);

        Assert.Equal(CivCommands.SetReadFunction, frame[4]);
        Assert.Equal(CivCommands.FuncRepeaterTone, frame[5]);
        Assert.Equal(expected, frame[6]);
    }

    [Theory]
    [InlineData(true, 0x01)]
    [InlineData(false, 0x00)]
    public void SetToneSquelch_BuildsCommand1643(bool on, byte expected)
    {
        var builder = new CivFrameBuilder(CivCommands.Addr705);
        var frame = builder.SetToneSquelch(on);

        Assert.Equal(CivCommands.SetReadFunction, frame[4]);
        Assert.Equal(CivCommands.FuncToneSquelch, frame[5]);
        Assert.Equal(expected, frame[6]);
    }

    [Theory]
    [InlineData(true, 0x01)]
    [InlineData(false, 0x00)]
    public void SetSplit_BuildsCommand0F(bool on, byte expected)
    {
        var builder = new CivFrameBuilder(CivCommands.Addr705);
        var frame = builder.SetSplit(on);

        // FE FE A4 E0 0F <00/01> FD
        Assert.Equal(CivCommands.SplitControl, frame[4]);
        Assert.Equal(expected, frame[5]);
        Assert.Equal(0xFD, frame[^1]);
    }

    [Fact]
    public void SetUnselectedVfoFrequency_BuildsCommand2501WithFreqBcd()
    {
        var builder = new CivFrameBuilder(CivCommands.Addr705);
        var frame = builder.SetUnselectedVfoFrequency(147_750_000);

        Assert.Equal(CivCommands.UnselVfoFreq, frame[4]);
        Assert.Equal(CivCommands.VfoUnselected, frame[5]);
        // 5-byte BCD operating-frequency payload decodes back to the TX frequency
        Assert.Equal(147_750_000,
            BcdCodec.DecodeFrequency(new[] { frame[6], frame[7], frame[8], frame[9], frame[10] }));
        Assert.Equal(0xFD, frame[^1]);
    }
}
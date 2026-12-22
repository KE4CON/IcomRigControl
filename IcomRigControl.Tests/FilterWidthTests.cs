using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using IcomRigControl.CivEngine;
using IcomRigControl.RigModel;
using Xunit;

namespace IcomRigControl.Tests;

/// <summary>
/// IF filter width, command 1A 03 (2026-12-21). Every vector is from the IC-705 CI-V Reference,
/// "IF filter width settings", p.19: SSB/CW/RTTY 0-9 = 50-500 Hz (50 Hz); SSB/CW 10-40 = 600 Hz-3.6 kHz
/// (100 Hz); RTTY 10-31 = 600 Hz-2.7 kHz; AM 0-49 = 200 Hz-10.0 kHz (200 Hz).
/// </summary>
[Collection("SerialIo")]
public class FilterWidthTests
{
    [Theory]
    [InlineData(0, FilterWidthKind.SsbCw, 50)]
    [InlineData(9, FilterWidthKind.SsbCw, 500)]
    [InlineData(10, FilterWidthKind.SsbCw, 600)]
    [InlineData(28, FilterWidthKind.SsbCw, 2400)]
    [InlineData(40, FilterWidthKind.SsbCw, 3600)]
    [InlineData(9, FilterWidthKind.Rtty, 500)]
    [InlineData(31, FilterWidthKind.Rtty, 2700)]
    [InlineData(0, FilterWidthKind.Am, 200)]
    [InlineData(29, FilterWidthKind.Am, 6000)]
    [InlineData(49, FilterWidthKind.Am, 10000)]
    public void IndexToHz_MatchesTheReferenceTable(int index, FilterWidthKind kind, int hz)
    {
        Assert.Equal(hz, FilterWidth.IndexToHz(index, kind));
        Assert.Equal(index, FilterWidth.HzToIndex(hz, kind));
    }

    [Fact]
    public void TableSizes_MatchTheReference()
    {
        Assert.Equal(41, FilterWidth.Steps(FilterWidthKind.SsbCw).Length);
        Assert.Equal(32, FilterWidth.Steps(FilterWidthKind.Rtty).Length);
        Assert.Equal(50, FilterWidth.Steps(FilterWidthKind.Am).Length);
        Assert.Empty(FilterWidth.Steps(FilterWidthKind.None));
    }

    [Fact]
    public void HzToIndex_ClampsAndRoundsToTheNearestStep()
    {
        Assert.Equal(31, FilterWidth.HzToIndex(3600, FilterWidthKind.Rtty)); // RTTY stops at 2.7 kHz
        Assert.Equal(0, FilterWidth.HzToIndex(10, FilterWidthKind.SsbCw));
        Assert.Equal(28, FilterWidth.HzToIndex(2420, FilterWidthKind.SsbCw));
        Assert.Equal(-1, FilterWidth.HzToIndex(2400, FilterWidthKind.None));
    }

    [Theory]
    [InlineData(0, 0x00)]
    [InlineData(9, 0x09)]
    [InlineData(28, 0x28)]
    [InlineData(49, 0x49)]
    public void Index_IsOneBcdByte(int index, byte bcd)
    {
        Assert.Equal(bcd, FilterWidth.EncodeIndex(index));
        Assert.Equal(index, FilterWidth.DecodeIndex(bcd));
    }

    [Theory]
    [InlineData("USB", FilterWidthKind.SsbCw)]
    [InlineData("LSB", FilterWidthKind.SsbCw)]
    [InlineData("USB-D", FilterWidthKind.SsbCw)]
    [InlineData("CW-R", FilterWidthKind.SsbCw)]
    [InlineData("RTTY", FilterWidthKind.Rtty)]
    [InlineData("RTTY-R", FilterWidthKind.Rtty)]
    [InlineData("AM", FilterWidthKind.Am)]
    [InlineData("FM", FilterWidthKind.None)]
    [InlineData("DV", FilterWidthKind.None)]
    [InlineData("", FilterWidthKind.None)]
    public void ModeChoosesTheTable(string mode, FilterWidthKind kind) =>
        Assert.Equal(kind, Transceiver.FilterWidthKindFor(mode));

    [Fact]
    public void Labels_ReadNaturally()
    {
        Assert.Equal("500 Hz", FilterWidth.Label(500));
        Assert.Equal("2.4 kHz", FilterWidth.Label(2400));
        Assert.Equal("10.0 kHz", FilterWidth.Label(10000));
    }

    [Fact]
    public async Task SetFilterWidthAsync_SendsCommand1A03_AndCachesTheWidth()
    {
        var transport = new FakeCivTransport();
        var tx = new Transceiver(transport, RadioModel.IC7300);
        await tx.ConnectAsync();
        await tx.SetModeAsync("USB");

        int? raised = null;
        tx.FilterWidthChanged += (_, hz) => raised = hz;
        await tx.SetFilterWidthAsync(2400);

        // FE FE 94 E0 1A 03 28 FD  (index 28 = 2.4 kHz)
        Assert.Equal(new byte[] { 0xFE, 0xFE, 0x94, 0xE0, 0x1A, 0x03, 0x28, 0xFD }, transport.WrittenFrames.Last());
        Assert.Equal(2400, tx.FilterWidthHz);
        Assert.Equal(2400, raised);
    }

    [Fact]
    public async Task FilterWidthReply_IsDecodedForTheCurrentMode()
    {
        var transport = new FakeCivTransport();
        var tx = new Transceiver(transport, RadioModel.IC705);
        await tx.ConnectAsync();
        await tx.SetModeAsync("AM");

        await tx.ReadFilterWidthAsync();
        Assert.Equal(new byte[] { 0xFE, 0xFE, 0xA4, 0xE0, 0x1A, 0x03, 0xFD }, transport.WrittenFrames.Last());

        transport.SimulateIncoming(new byte[] { 0xFE, 0xFE, 0xE0, 0xA4, 0x1A, 0x03, 0x29, 0xFD }); // AM index 29
        var deadline = DateTime.UtcNow.AddSeconds(5);
        while (tx.FilterWidthHz == 0 && DateTime.UtcNow < deadline) await Task.Delay(20);
        Assert.Equal(6000, tx.FilterWidthHz);
    }

    [Fact]
    public async Task InFm_NothingIsSent()
    {
        var transport = new FakeCivTransport();
        var tx = new Transceiver(transport, RadioModel.IC7300);
        await tx.ConnectAsync();
        await tx.SetModeAsync("FM");
        int before = transport.WrittenFrames.Count;

        await tx.SetFilterWidthAsync(2400);
        await tx.ReadFilterWidthAsync();

        Assert.Equal(before, transport.WrittenFrames.Count);
        Assert.Equal(0, tx.FilterWidthHz);
    }

    [Fact]
    public void BothLayouts_ShowTheWidthControl()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "IcomRigControl.slnx"))) dir = dir.Parent;
        Assert.NotNull(dir);
        foreach (var view in new[] { "ConsolePanelView.axaml", "RadioPanelView.axaml" })
        {
            string xaml = File.ReadAllText(Path.Combine(dir!.FullName, "IcomRigControl.UI", "Views", view));
            Assert.Contains("{Binding FilterWidthChoices}", xaml);
            Assert.Contains("NarrowFilterWidthCommand", xaml);
            Assert.Contains("WidenFilterWidthCommand", xaml);
        }
    }
}

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;
using IcomRigControl.CivEngine;
using IcomRigControl.RigModel;
using IcomRigControl.Services;
using Xunit;

namespace IcomRigControl.Tests;

/// The Ham Radio Deluxe link: the message format, every request, and transmit safety.
/// The client side follows the published JS8Call / WSJT-X client step by step; DM780 itself is untested.
[Collection("SerialIo")]
public class HrdRadioServerTests
{
    private static readonly byte[] GetIdMessage =
    {
        0x1E, 0, 0, 0, 0xCD, 0xAB, 0x34, 0x12, 0x34, 0x12, 0xCD, 0xAB, 0, 0, 0, 0, // size 30, two marks, checksum
        (byte)'g', 0, (byte)'e', 0, (byte)'t', 0, (byte)' ', 0, (byte)'i', 0, (byte)'d', 0, 0, 0,
    };

    private static async Task<(Transceiver Rig, FakeCivTransport Radio)> ConnectedRigAsync(RadioModel model = RadioModel.IC7300)
    {
        var radio = new FakeCivTransport();
        var rig = new Transceiver(radio, model);
        await rig.ConnectAsync();
        return (rig, radio);
    }

    private static Task<string> Ask(HrdRadioServer server, string request, HrdRadioServer.Session? session = null) =>
        server.AnswerAsync(request, session ?? new HrdRadioServer.Session(), CancellationToken.None);

    // ── The message format ───────────────────────────────────────────────

    [Fact]
    public void BinaryMessage_MatchesThePublishedClientByteForByte()
    {
        Assert.Equal(GetIdMessage, HrdProtocol.Encode("get id", HrdProtocol.Framing.Binary));
        var buffer = GetIdMessage.ToList();
        Assert.Equal(new HrdProtocol.Request("get id", HrdProtocol.Framing.Binary), HrdProtocol.TakeRequest(buffer));
        Assert.Empty(buffer);
    }

    [Theory]
    [InlineData(HrdProtocol.Framing.Binary)]
    [InlineData(HrdProtocol.Framing.Text)]
    public void Requests_ArrivingOneByteAtATime_AreEachReadOnce(HrdProtocol.Framing framing)
    {
        var sent = new[] { "get context", "[1] get frequency", "[1] set dropdown Mode USB 1" };
        var buffer = new List<byte>();
        var got = new List<string>();
        foreach (byte b in sent.SelectMany(s => HrdProtocol.Encode(s, framing)))
        {
            buffer.Add(b);
            while (HrdProtocol.TakeRequest(buffer) is { } r)
            {
                Assert.Equal(framing, r.Framing);
                got.Add(r.Text);
            }
        }
        Assert.Equal(sent, got);
    }

    [Theory]
    [InlineData("get id\r")]
    [InlineData("get id\n")]
    [InlineData("\r\nget id\r\n")]
    public void TextRequest_AcceptsEitherLineEnding(string wire)
    {
        var request = HrdProtocol.TakeRequest(wire.Select(c => (byte)c).ToList());
        Assert.Equal("get id", request!.Value.Text);
    }

    [Fact]
    public void BadBinaryMessages_AreRefused()
    {
        var wrongMark = GetIdMessage.ToList();
        wrongMark[4] = 0;
        Assert.Throws<InvalidDataException>(() => HrdProtocol.TakeRequest(wrongMark));
        var tooBig = GetIdMessage.ToList();
        tooBig[2] = 0xFF;
        Assert.Throws<InvalidDataException>(() => HrdProtocol.TakeRequest(tooBig));
        var tooSmall = GetIdMessage.ToList();
        tooSmall[0] = 3;
        Assert.Throws<InvalidDataException>(() => HrdProtocol.TakeRequest(tooSmall));
    }

    // ── Answers ──────────────────────────────────────────────────────────

    [Theory]
    [InlineData(RadioModel.IC7300, "IC-7300")]
    [InlineData(RadioModel.IC7300MK2, "IC-7300MK2")]
    [InlineData(RadioModel.IC705, "IC-705")]
    public async Task NamesTheRadio(RadioModel model, string name)
    {
        var (rig, _) = await ConnectedRigAsync(model);
        var server = new HrdRadioServer(rig);
        Assert.Equal(name, await Ask(server, "[1] Get Radio"));
        Assert.Equal($"1:{name}", await Ask(server, "get radios"));
        Assert.Equal(model == RadioModel.IC705, (await Ask(server, "get dropdown-list {Mode}")).EndsWith(",DV"));
    }

    [Fact]
    public async Task NoRadioConnected_ReportsNoRadio()
    {
        var server = new HrdRadioServer(new Transceiver(new FakeCivTransport(), RadioModel.IC7300));
        Assert.Equal("", await Ask(server, "get radios"));
        Assert.Equal("", await Ask(server, "get radio"));
    }

    [Fact]
    public async Task FrequencyModeAndSplit_SetAndReadBack()
    {
        var (rig, radio) = await ConnectedRigAsync();
        var server = new HrdRadioServer(rig);

        Assert.Equal("OK", await Ask(server, "[1] set frequency-hz 14070000"));
        Assert.Equal("14070000", await Ask(server, "[1] get frequency"));
        Assert.Equal("14070000-14070000", await Ask(server, "[1] get frequencies")); // other VFO not read yet
        Assert.Equal("OK", await Ask(server, "[1] set dropdown Mode CW-R 6"));
        Assert.Equal("Mode: CW-R", await Ask(server, "[1] get dropdown-text {Mode}"));
        Assert.Equal("OK", await Ask(server, "[1] set dropdown mode ? 1")); // unknown name: its number counts
        Assert.Equal("USB", rig.Mode);
        Assert.Equal("OK", await Ask(server, "[1] set button-select Split 1"));
        Assert.Equal("1", await Ask(server, "[1] get button-select Split"));

        Assert.Equal("OK", await Ask(server, "[1] set frequencies-hz 14070000 14072000"));
        var builder = new CivFrameBuilder(0x94);
        Assert.Contains(radio.WrittenFrames, f => f.SequenceEqual(builder.SetUnselectedVfoFrequency(14_072_000)));
    }

    [Fact]
    public async Task SettingTheModeItIsAlreadyIn_SendsNothing()
    {
        var (rig, radio) = await ConnectedRigAsync();
        await rig.SetModeAsync("USB");
        int before = radio.WrittenFrames.Count;
        Assert.Equal("OK", await Ask(new HrdRadioServer(rig), "[1] set dropdown Mode USB 1"));
        Assert.Equal(before, radio.WrittenFrames.Count);
    }

    [Theory]
    [InlineData("[1] set frequency-hz 500000000")]
    [InlineData("[1] set frequency-hz -5")]
    [InlineData("[1] set frequency-hz abc")]
    [InlineData("[1] set frequencies-hz 14070000")]
    [InlineData("[1] set frequencies-hz 14070000 99")]
    [InlineData("[1] set dropdown Mode Nonsense 40")]
    [InlineData("[1] set button-select TX 2")]
    [InlineData("[1] set slider-pos IC-7300 RF~power 900")]
    [InlineData("[1] set button-select Launch 1")]
    [InlineData("[1] make coffee")]
    [InlineData("nonsense")]
    public async Task BadRequests_AreRefused_AndNothingIsSent(string request)
    {
        var (rig, radio) = await ConnectedRigAsync();
        int before = radio.WrittenFrames.Count;
        Assert.Equal("Error", await Ask(new HrdRadioServer(rig), request));
        Assert.Equal(before, radio.WrittenFrames.Count);
    }

    [Fact]
    public async Task ButtonsAndSliders_ReachTheRadio()
    {
        var (rig, _) = await ConnectedRigAsync();
        var server = new HrdRadioServer(rig);
        Assert.Equal("OK", await Ask(server, "[1] set button-select NB 1"));
        Assert.Equal("1", await Ask(server, "[1] get button-select {NB}"));
        Assert.Equal("0,255", await Ask(server, "[1] get slider-range IC-7300 RF~power"));
        Assert.Equal("OK", await Ask(server, "[1] set slider-pos IC-7300 RF~power 64"));
        Assert.Equal("64", await Ask(server, "[1] get slider-pos IC-7300 RF~power"));
        Assert.Equal(64, rig.Levels[CivCommands.RfPower]);
    }

    [Fact]
    public async Task DataMode_IsReadFromTheRadio_AndSetWithItsFilterKept()
    {
        var (rig, radio) = await ConnectedRigAsync();
        await rig.SetModeAsync("USB");
        var server = new HrdRadioServer(rig);
        // The radio answers each 26 00 read: USB, data off, FIL2.
        byte[] reply = { 0xFE, 0xFE, 0xE0, 0x94, 0x26, 0x00, 0x01, 0x00, 0x02, 0xFD };
        async Task<string> AskWithRadio(string request)
        {
            int before = Reads();
            var asking = Ask(server, request);
            var deadline = DateTime.UtcNow.AddSeconds(5);
            while (Reads() == before && !asking.IsCompleted && DateTime.UtcNow < deadline) await Task.Delay(5);
            radio.SimulateIncoming(reply);
            return await asking;
        }
        int Reads() => radio.WrittenFrames.Count(f => f.Length == 7 && f[4] == 0x26 && f[5] == 0x00);

        Assert.Equal("Data: Off", await AskWithRadio("[1] get dropdown-text {Data}"));
        Assert.Equal("OK", await AskWithRadio("[1] set dropdown Data D1 1"));
        Assert.Contains(radio.WrittenFrames, f => f.SequenceEqual(new CivFrameBuilder(0x94).SetModeWithData(0x01, true, 0x02)));
        Assert.Equal("Data: D1", await Ask(server, "[1] get dropdown-text {Data}"));
        Assert.Equal("Mode: USB", await Ask(server, "[1] get dropdown-text {Mode}"));
    }

    [Fact]
    public async Task SMeter_UsesTheFormInHrdsOwnExample()
    {
        var (rig, radio) = await ConnectedRigAsync();
        var server = new HrdRadioServer(rig);
        radio.SimulateIncoming(new byte[] { 0xFE, 0xFE, 0xE0, 0x94, 0x15, 0x02, 0x01, 0x20, 0xFD });
        Assert.Equal("S9,120,255", await Ask(server, "[1] get smeter-main"));
        radio.SimulateIncoming(new byte[] { 0xFE, 0xFE, 0xE0, 0x94, 0x15, 0x02, 0x02, 0x41, 0xFD });
        Assert.Equal("S9+60,241,255", await Ask(server, "[1] get smeter-main"));
    }

    [Fact]
    public async Task EachDifferentRequest_IsReportedOnce()
    {
        var (rig, _) = await ConnectedRigAsync();
        var server = new HrdRadioServer(rig);
        var seen = new List<HrdRequestSeen>();
        server.RequestSeen += (_, s) => seen.Add(s);
        await Ask(server, "[1] set frequency-hz 7070000");
        await Ask(server, "[1] set frequency-hz 7071000");
        await Ask(server, "[1] get waterfall");
        await Ask(server, "[1] get waterfall");
        Assert.Equal(new[] { true, false }, seen.Select(s => s.Understood));
        Assert.Equal("get waterfall", seen[1].Request);
    }

    // ── Transmit safety ──────────────────────────────────────────────────

    [Fact]
    public async Task Transmit_IsRefusedInReceiveOnly()
    {
        var (rig, radio) = await ConnectedRigAsync();
        rig.TransmitInhibited = true;
        int before = radio.WrittenFrames.Count;
        Assert.Equal("Error", await Ask(new HrdRadioServer(rig), "[1] set button-select TX 1"));
        Assert.False(rig.PttActive);
        Assert.Equal(before, radio.WrittenFrames.Count);
    }

    [Theory]
    [InlineData(true)]  // the program goes away
    [InlineData(false)] // the link is stopped here
    public async Task LosingTheProgramWhileTransmitting_UnkeysTheRadio(bool clientLeaves)
    {
        var (rig, _) = await ConnectedRigAsync();
        await using var server = new HrdRadioServer(rig, FreePort());
        server.Start();
        using var client = new Client(server.Port);
        Assert.Equal("OK", await client.Ask("[1] set button-select TX 1"));
        Assert.True(rig.PttActive);

        if (clientLeaves) client.Dispose(); else server.Stop();
        await WaitFor(() => !rig.PttActive);
    }

    // ── The whole start-up of the published client, over a real connection ──

    [Fact]
    public async Task PublishedClientsStartUp_Works()
    {
        var (rig, _) = await ConnectedRigAsync();
        await rig.SetFrequencyAsync(14_074_000);
        await rig.SetModeAsync("USB");
        await using var server = new HrdRadioServer(rig, FreePort());
        server.Start();
        using var client = new Client(server.Port);

        Assert.Equal("1", await client.Ask("get context"));
        Assert.NotEqual("", await client.Ask("get id"));
        Assert.NotEqual("", await client.Ask("get version"));
        Assert.Equal("1:IC-7300", await client.Ask("get radios"));
        Assert.Equal("IC-7300", await client.Ask("get radio"));
        Assert.Equal("2", await client.Ask("[1] get vfo-count"));
        Assert.Contains("TX", (await client.Ask("[1] get buttons")).Split(','));
        foreach (string dropdown in (await client.Ask("[1] get dropdowns")).Split(','))
        {
            var items = (await client.Ask($"[1] get dropdown-list {{{dropdown}}}")).Split(',');
            Assert.True(items.Length > 1);
        }
        foreach (string slider in (await client.Ask("[1] get sliders")).Split(','))
            Assert.Equal("0,255", await client.Ask($"[1] get slider-range IC-7300 {slider.Replace(' ', '~')}"));

        // It finds the radio's tuning step by setting an odd frequency and reading it back.
        Assert.Equal("OK", await client.Ask("[1] set frequency-hz 14074055"));
        Assert.Equal("14074055", await client.Ask("[1] get frequency"));
        Assert.Equal("OK", await client.Ask("[1] set button-select TX 1"));
        Assert.Equal("1", await client.Ask("[1] get button-select TX"));
        Assert.Equal("OK", await client.Ask("[1] set button-select TX 0"));
        Assert.False(rig.PttActive);
        Assert.Equal(1, server.ClientCount);
    }

    private static int FreePort()
    {
        var l = new TcpListener(IPAddress.Loopback, 0);
        l.Start();
        int p = ((IPEndPoint)l.LocalEndpoint).Port;
        l.Stop();
        return p;
    }

    private static async Task WaitFor(Func<bool> done)
    {
        var deadline = DateTime.UtcNow.AddSeconds(10);
        while (!done() && DateTime.UtcNow < deadline) await Task.Delay(10);
        Assert.True(done());
    }

    /// Sends and reads the binary form, as the published client does with HRD 5 and later.
    private sealed class Client : IDisposable
    {
        private readonly TcpClient _tcp = new();
        private readonly List<byte> _buffer = new();
        public Client(int port) => _tcp.Connect(IPAddress.Loopback, port);

        public async Task<string> Ask(string request)
        {
            using var limit = new CancellationTokenSource(TimeSpan.FromSeconds(20));
            var stream = _tcp.GetStream();
            await stream.WriteAsync(HrdProtocol.Encode(request, HrdProtocol.Framing.Binary), limit.Token);
            var chunk = new byte[1024];
            while (true)
            {
                if (HrdProtocol.TakeRequest(_buffer) is { } reply) return reply.Text;
                int n = await stream.ReadAsync(chunk, limit.Token);
                if (n == 0) throw new EndOfStreamException();
                _buffer.AddRange(chunk.Take(n));
            }
        }

        public void Dispose() => _tcp.Dispose();
    }
}

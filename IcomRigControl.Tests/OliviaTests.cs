using IcomRigControl.CivEngine;
using IcomRigControl.Services;
using Xunit;

namespace IcomRigControl.Tests;

public class OliviaTests
{
    private const string Message = "CQ de KE4CON 73!";

    /// Tone numbers made by fldigi's own encoder (pj_mfsk.h, built and run separately), two hex digits
    /// a tone. They tie our sender to other programs rather than only to our own receiver.
    [Theory]
    [InlineData(false, 4, 250, "0101020102020201020002020303010303010102000100030000030102030002010100020001020102020203010302000303020200000202020303020103010001030300010100010202030300000303000203020003010203030101020101030301030101000203000201000002020202020200020001010302030003030203000302000203030303020203030200010102020203010200020300010103020102010201020201010102000003000100030203000102020302020200000101010002030200000003020002020002020201030300010201000301000002030002000201010203000302020203020201010101000001030301010200030103010001020000030201030203000302030201010001010303010302010302010101020001030000020000030201010100000100010302020102010101020203020103020102000300000203020001000301020300020202020101020302030202030202010003010300020300000002030201030201020203030000000200010202000102000001000301020300030001000303020303030301030003010001010102030000010101010300030200000301020102020101000100000203010003020203030003000000030002000001010301030101020001000300000301020300020101000200010201020202030103020001010000020200000001010003010302")]
    [InlineData(false, 8, 500, "070604030404040704060504030305010602070500030006000101050505060506030004060707030404020205070500050304040100040504010707010305000403030007040404050400050203050006040605070006010002070500040500000300020502000007040201040500010705050601060505030201000100030006050202000000030406050406040704020603010602030005060300050506050002030202030307040402020702020201070000020605060604000501030500010705000205020605050407050204020100070500030704000103000207060506030706030007030306020205070202060507020003070307070106020506060105030603030506070700060606030706070303010702060003050603010105020000010107060700050200000703040704070502030100030406010002070203040605000101060001020707010707040601020507010407050200070100020703050205070002020400010407000605050206010105000402040001050302")]
    [InlineData(false, 16, 500, "07070b0104090804040c0a0e0302070a0f0b070b0006030a000d0f020e0f020b0d0600080a0a0a0104080a090b0f090605020b0e06010b0b04030d0d0d03040000030b05020e0e0c05040b09030900010b090b0e05070903020302040d020901020a0804040504010d080306030c060509080f030b08090a0e050803060607020b0900000f08040a020f030a020e09010100060709020509040b0c0b0d06060d0a060f000a05020609050704010d030400070e0b040b09010b0b0a0d0504040f0d040203010d0e010e0f030c0606010f03040f0a030e040c0c0207030d07050d050003070d0b06090c0e09060c0e050e0b080902070c06000a090f010c0e090b")]
    [InlineData(false, 32, 1000, "1f1f111e161c101515031a090f0f1b151e150b1f1806010f0c0a1f17171b0a1d07180c08151714011c10090e1d1f1d02191e0408180316160805191515031c060417171f141e1e161314180317030d0e07091c1b121d1112071a040e0d041904150003111100141a1b101e1c09011b10171815141c07111e19081d0703101d081c071300020a0d13191c0c0b000a1d16071a13191605041e1f131c1c141a11040b1b0613171f03191d0d0104100b050e1c130710130f02001400150a190513031709041a001b1b0d0312131c1e02151309050917070f1a16111a0b011c011417081819090b150313071000021a0b00061f1f1d0d191e08000909130c191c1b17")]
    [InlineData(false, 64, 2000, "2f2e131d2f3e1013113022321b1b1d0e3f042f1d021e0f3628153d2d2b2b3a1c3618062c123b091823201a172d392712351a1221011e1c2d100f313d25022c03060425110300240311312b26221008241c24271435111b182d071b00243322340014140e262b2a3f2a341a0f381319083d1302011530091e362200393d2a1f05151c2a30141139063a390524360719393023172a0c3d1c28142b1c30110715051500031f1513053e0f210e18333b172a23103b2d191719002b27350d24263815")]
    [InlineData(true, 4, 250, "01000302010303030303000302000001020103000003030103000201010201010200000201020302010002000302010303030202020001020301020002020201010001000000000200020100000200010201010201000000000103020300010100030201030101010303000301010300000301020100020200010100010201010000000001000102020303010203020001030200020203020002030103030102020003030001010002010200010000000200000002000203010303030103020102010302010300020101010003030203000302030100010300010201010202000100030201030303030300030200000100030102020101030102000303000303")]
    [InlineData(true, 8, 500, "070001040205030201010005020000030401050103010701050007030207070606000105040201040701000301050700010006040300040107060601020106060003070307010707010701050706010600060705050605070607050003070707010003070407030303020105020101060203050000010000050106060506010604060104020500040505020005020407010604020500020600070405030402010200060305050100000704030101040204030204030405060306010703060602")]
    [InlineData(true, 16, 1000, "0b000c0e070f0c090f0200090201000108060d030a020d07050109010b040407010c04000c00020b060804060a0802020406040e070102060a070c0d050107070a0003050100040d02030c04080f0b030d0f090608040e0d0c090e020503040b04060f0e070e000e070b0406050f0b090603080f0b00070c0c0b0b020d090903")]
    [InlineData(true, 32, 1000, "0b010f13171f071f1d1200160a05001b100f1f03121b141d0e0c1c0f0e130b1e080714141902071f10091a120f0f1a1f07100e100701070b09030915121b070608190d0d03091a19110d161405000618090007051c18110c1d151f040d1210071601061e130b1a0303111c1507011c0e111b141a1e080b0c010f1e1d0c18060e")]
    public void Encoder_MakesTheSameTonesAsFldigi(bool contestia, int tones, int bandwidth, string expected)
    {
        var profile = new OliviaProfile(contestia, tones, bandwidth);
        byte[] text = System.Text.Encoding.ASCII.GetBytes(Message);
        var hex = new System.Text.StringBuilder();
        for (int i = 0; i < text.Length; i += profile.BitsPerSymbol)
        {
            var block = new byte[profile.BitsPerSymbol];
            text.AsSpan(i, Math.Min(block.Length, text.Length - i)).CopyTo(block);
            foreach (int tone in OliviaCode.EncodeBlock(profile, block)) hex.Append(tone.ToString("x2"));
        }
        Assert.Equal(expected, hex.ToString());
    }

    [Fact]
    public void Modes_AreTheOnesFldigiOffers()
    {
        Assert.Equal(18, OliviaProfile.OliviaModes.Count);
        Assert.Equal(19, OliviaProfile.ContestiaModes.Count);
        Assert.Contains(OliviaProfile.ContestiaModes, m => m.Name == "Contestia 16/250");
        Assert.DoesNotContain(OliviaProfile.OliviaModes, m => m.Name == "Olivia 16/250");
        Assert.Equal("Olivia 8/500", OliviaProfile.Find("no such mode").Name);
        Assert.Equal(new OliviaProfile(true, 4, 250, 2000), OliviaProfile.Find("Contestia 4/250", 5000));
    }

    [Theory]
    [InlineData("Olivia 8/500", 44100, 0.0)]
    [InlineData("Olivia 8/500", 48000, 1.0)]
    [InlineData("Olivia 32/1000", 44100, 1.0)]
    [InlineData("Olivia 64/2000", 44100, 0.5)]
    [InlineData("Contestia 8/500", 44100, 1.0)]
    [InlineData("Contestia 4/1000", 48000, 0.5)]
    public void Receiver_CopiesOurOwnSignal(string mode, int rate, double noise)
    {
        var profile = OliviaProfile.Find(mode);
        string expected = profile.Contestia ? Message.ToUpperInvariant() : Message;
        Assert.Contains(expected, Receive(profile, WithNoise(OliviaModulator.Modulate(Message, profile, rate), profile, rate, noise), rate));
    }

    [Theory]
    [InlineData(60)]
    [InlineData(-90)]
    public void Receiver_CopiesAnOffTuneSignal_AndSaysWhichWay(int offHz)
    {
        var profile = OliviaProfile.Find("Olivia 8/500");
        var sent = OliviaModulator.Modulate(Message, profile with { CenterHz = 1500 + offHz }, 8000);
        var receiver = new OliviaReceiver(profile, 8000);
        string text = "";
        double measured = 0;
        foreach (var part in WithNoise(sent, profile, 8000, 0.3).Chunk(1024))
        {
            string more = receiver.Feed(part);
            if (more.Length > 0) measured = receiver.OffsetHz;
            text += more;
        }
        Assert.Contains(Message, text);
        Assert.InRange(measured, offHz - 32, offHz + 32); // one step is 31.25 Hz
    }

    [Fact]
    public void Receiver_CopiesThroughASteadyCarrierInsideTheSignal()
    {
        var profile = OliviaProfile.Find("Olivia 8/500");
        float[] audio = WithNoise(OliviaModulator.Modulate(Message, profile, 8000), profile, 8000, 0.2);
        for (int i = 0; i < audio.Length; i++) audio[i] += (float)(1.6 * Math.Cos(2 * Math.PI * 1430 * i / 8000));
        Assert.Contains(Message, Receive(profile, audio, 8000));
    }

    [Fact]
    public void Olivia_KeepsLineEndsAccentsAndBackspaces()
    {
        var profile = OliviaProfile.Find("Olivia 8/500");
        string text = Receive(profile, WithNoise(
            OliviaModulator.Modulate("José\r\n73 from\b\b\b\bde KE4CON", profile, 8000), profile, 8000, 0.1), 8000);
        Assert.Contains("José\n73 from\b\b\b\bde KE4CON", text);
        Assert.Contains("José\n73 de KE4CON", ReceivedText.Append("", text));
    }

    [Fact]
    public void Receiver_StaysQuietOnSilenceAndNoise()
    {
        var profile = OliviaProfile.Find("Olivia 8/500");
        Assert.Equal("", Receive(profile, new float[8000 * 60], 8000));
        string stray = Receive(profile, WithNoise(new float[8000 * 180], profile, 8000, 0.1), 8000);
        Assert.True(stray.Length <= 6, $"Printed on noise: {stray}");
    }

    [Fact]
    public void Seconds_MatchesTheAudio()
    {
        foreach (var profile in OliviaProfile.OliviaModes.Concat(OliviaProfile.ContestiaModes))
            Assert.Equal(OliviaModulator.Modulate(Message, profile, 8000).Length / 8000.0,
                OliviaModulator.Seconds(Message, profile), 2);
    }

    [Fact]
    public void Modulate_NeverClips_AndRefusesABadCenter()
    {
        foreach (var profile in OliviaProfile.OliviaModes)
            Assert.InRange(OliviaModulator.Modulate(Message, profile, 8000).Max(Math.Abs), 0.5f, 1f);
        Assert.Throws<ArgumentException>(() => OliviaModulator.Modulate("x", new OliviaProfile(false, 8, 500, 300)));
    }

    [Fact]
    public void ReceivedText_BackspaceStopsAtTheLineStart_AndOldTextIsDropped()
    {
        Assert.Equal("ab\nd", ReceivedText.Append("ab\nc", "\b\b\bd"));
        Assert.Equal("cdef", ReceivedText.Append("abcd", "ef", 4));
    }

    [Fact]
    public void Service_RaisesTextAndSignal_AndSurvivesAFailingListener()
    {
        var capture = new FakeCapture();
        var profile = OliviaProfile.Find("Contestia 8/500");
        var service = new OliviaReceiveService(capture, profile, 8000);
        string text = "";
        bool copied = false;
        service.TextDecoded += (_, t) => { text += t; throw new InvalidOperationException("listener failed"); };
        service.SignalChanged += (_, s) => copied |= s.Copying;
        service.Start();
        foreach (var part in WithNoise(OliviaModulator.Modulate(Message, profile, 8000), profile, 8000, 0.05).Chunk(1000))
            capture.Push(part.Select(v => (short)Math.Clamp(v * 20000, -32768, 32767)).ToArray());
        service.Stop();

        Assert.Contains(Message.ToUpperInvariant(), text);
        Assert.True(copied);
        Assert.Equal("listener failed", service.LastError);
        Assert.False(capture.IsCapturing);
    }

    /// Adds white noise, and enough of it after the signal for the receiver to finish.
    private static float[] WithNoise(float[] audio, OliviaProfile p, int rate, double level)
    {
        var random = new Random(7);
        double tail = 7 * p.BlockSeconds + 48.0 * p.SymbolLength / OliviaProfile.BaseRate;
        var noisy = new float[audio.Length + (int)(tail * rate)];
        audio.CopyTo(noisy, 0);
        for (int i = 0; i < noisy.Length; i++)
            noisy[i] += (float)(level * Math.Sqrt(-2 * Math.Log(1 - random.NextDouble())) * Math.Cos(2 * Math.PI * random.NextDouble()));
        return noisy;
    }

    private static string Receive(OliviaProfile profile, float[] audio, int rate)
    {
        var receiver = new OliviaReceiver(profile, rate);
        return string.Concat(audio.Chunk(1024).Select(part => receiver.Feed(part)));
    }

    private sealed class FakeCapture : IAudioCapture
    {
        public bool IsCapturing { get; private set; }
        public event EventHandler<short[]>? SamplesCaptured;
        public void Start(int sampleRateHz, string? deviceName = null) => IsCapturing = true;
        public void Stop() => IsCapturing = false;
        public List<string> GetAvailableDevices() => new();
        public void Push(short[] samples) => SamplesCaptured?.Invoke(this, samples);
    }
}

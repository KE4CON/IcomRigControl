using System.Collections.Generic;
using System.Text;
using IcomRigControl.CivEngine;
using Xunit;

namespace IcomRigControl.Tests;

public class Mt63CoreTests
{
    // Walsh transform pair must round-trip (scaled by Len) — a basic sanity anchor.
    [Fact]
    public void Walsh_ForwardThenInverse_RoundTrips()
    {
        var data = new double[] { 1, -1, 1, 1, -1, -1, 1, -1 };
        var work = (double[])data.Clone();
        Mt63Dsp.WalshTrans(work, 8);
        Mt63Dsp.WalshInvTrans(work, 8);
        for (int i = 0; i < 8; i++) Assert.Equal(data[i] * 8, work[i], 9);
    }

    // Encode a message, convert each symbol's bits to soft values, feed the decoder, and
    // confirm the text survives the interleave/Walsh FEC round-trip (ignoring the fixed
    // interleaver latency by searching for the message in the decoded stream).
    [Theory]
    [InlineData(32)] // short interleave
    [InlineData(64)] // long interleave
    public void EncodeThenDecode_RoundTrips(int interleave)
    {
        int[] pattern = interleave == 64 ? Mt63Data.LongIntlvPatt : Mt63Data.ShortIntlvPatt;
        var enc = new Mt63Encoder(Mt63Data.DataCarriers, interleave, pattern);
        var dec = new Mt63Decoder(Mt63Data.DataCarriers, interleave, pattern);

        // Lead-in + message + flush, so the interleaver pipes fill and drain.
        string msg = "CQ CQ DE KE4CON MT63";
        string stream = new string('\0', interleave + 8) + msg + new string('\0', 2 * interleave + 8);

        var soft = new double[Mt63Data.DataCarriers];
        var sb = new StringBuilder();
        foreach (char ch in stream)
        {
            enc.Process(ch);
            for (int i = 0; i < Mt63Data.DataCarriers; i++)
                soft[i] = enc.Output[i] == 1 ? 1.0 : -1.0; // bit1=no flip=differential +1
            int code = dec.Process(soft);
            sb.Append(code is >= 32 and < 127 ? (char)code : ' ');
        }

        Assert.Contains(msg, sb.ToString());
    }
}

public class Mt63AudioTests
{
    // Full transmit round-trip: text -> encode -> modulate to audio -> matched demodulate ->
    // decode -> text. Exercises the real DBPSK synthesis (64 staggered shaped carriers) and the
    // matched demodulator, on top of the Walsh/interleave FEC. Known-timing (no acquisition),
    // which is the transmit-first scope.
    [Theory]
    [InlineData(1000, false, 44100)]
    [InlineData(1000, false, 48000)]
    [InlineData(500, false, 44100)]
    [InlineData(2000, false, 44100)]
    [InlineData(1000, true, 44100)]   // long interleave
    public void TextRoundTripsThroughAudio(int bandwidth, bool longInterleave, int sampleRate)
    {
        var profile = new Mt63Profile(bandwidth, longInterleave);
        int il = profile.Interleave;
        var enc = new Mt63Encoder(Mt63Data.DataCarriers, il, profile.InterleavePattern);

        string msg = "CQ DE KE4CON";
        string stream = new string('\0', il + 4) + msg + new string('\0', 2 * il + 4);

        var symbols = new List<int[]>(stream.Length);
        foreach (char ch in stream)
        {
            enc.Process(ch);
            symbols.Add((int[])enc.Output.Clone());
        }

        var mod = new Mt63Modulator(profile, sampleRate);
        float[] audio = mod.Modulate(symbols);

        var demod = new Mt63Demodulator(profile, sampleRate);
        var soft = demod.Demodulate(audio, symbols.Count);
        Assert.Equal(symbols.Count, soft.Count);

        var dec = new Mt63Decoder(Mt63Data.DataCarriers, il, profile.InterleavePattern);
        var sb = new StringBuilder();
        foreach (var s in soft)
        {
            int code = dec.Process(s);
            sb.Append(code is >= 32 and < 127 ? (char)code : ' ');
        }

        Assert.Contains(msg, sb.ToString());
    }

    // The shared transmit helper (lead-in prime + flush) that the UI uses: text -> audio ->
    // matched demod -> decode must recover the message.
    [Fact]
    public void TransmitHelper_RoundTrips()
    {
        var profile = new Mt63Profile(1000, false);
        string msg = "TEST DE KE4CON K";
        float[] audio = Mt63Transmit.TextToAudio(msg, profile, 44100, out int leadIn);
        Assert.Equal(profile.Interleave, leadIn);

        // The helper pads lead-in (il) + message + flush (2*il); total data symbols:
        int dataSymbols = profile.Interleave + msg.Length + 2 * profile.Interleave;
        var demod = new Mt63Demodulator(profile, 44100);
        var soft = demod.Demodulate(audio, dataSymbols);

        var dec = new Mt63Decoder(Mt63Data.DataCarriers, profile.Interleave, profile.InterleavePattern);
        var sb = new StringBuilder();
        foreach (var s in soft)
        {
            int code = dec.Process(s);
            sb.Append(code is >= 32 and < 127 ? (char)code : ' ');
        }
        Assert.Contains(msg, sb.ToString());
    }

    // Carrier geometry sanity: 64 tones, BW/64 apart, lowest at center - BW/2.
    [Theory]
    [InlineData(1000)]
    [InlineData(500)]
    [InlineData(2000)]
    public void CarrierLayout_SpansBandwidth(int bandwidth)
    {
        var p = new Mt63Profile(bandwidth, false);
        Assert.Equal(1500.0 - bandwidth / 2.0, p.CarrierHz(0), 6);
        Assert.Equal(bandwidth / 64.0, p.CarrierHz(1) - p.CarrierHz(0), 6);
        // 64 carriers span (64-1) spacings = BW*63/64 below the full bandwidth top.
        Assert.Equal(1500.0 - bandwidth / 2.0 + 63 * (bandwidth / 64.0), p.CarrierHz(63), 6);
    }
}

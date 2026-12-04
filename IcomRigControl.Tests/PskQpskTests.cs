using System.Collections.Generic;
using System.Numerics;
using System.Text;
using IcomRigControl.CivEngine;
using Xunit;

namespace IcomRigControl.Tests;

public class PskConvolutionalCodeTests
{
    [Fact]
    public void Table_Has32Entries_AllQuadrants()
    {
        Assert.Equal(32, PskConvolutionalCode.PhaseShift.Length);
        foreach (int q in PskConvolutionalCode.PhaseShift) Assert.InRange(q, 0, 3);
    }

    [Fact]
    public void IdleAllZeros_Gives180EverySymbol()
    {
        // An all-zeros window must map to 180deg (quadrant 2) — the continuous reversals
        // that make QPSK idle look like BPSK idle (ARRL note).
        var enc = new PskConvolutionalCode();
        for (int i = 0; i < 10; i++) Assert.Equal(2, enc.EncodeBit(0));
    }

    [Fact]
    public void Trellis_NextStateAndOutput_MatchTheTable()
    {
        for (int s = 0; s < 16; s++)
            for (int b = 0; b < 2; b++)
            {
                int window = ((s << 1) | b) & 0x1F;
                Assert.Equal(PskConvolutionalCode.PhaseShift[window], PskConvolutionalCode.OutPhase[s, b]);
                Assert.Equal(window & 0xF, PskConvolutionalCode.NextState[s, b]);
            }
    }
}

public class QpskViterbiTests
{
    private static readonly Complex[] QuadrantVector =
    {
        new(1, 0), new(0, 1), new(-1, 0), new(0, -1), // 0, +90, 180, -90
    };

    [Fact]
    public void EncodeThenViterbi_RoundTripsAtBitLevel()
    {
        // Varicode bit stream for a message, with leading idle so the decoder's trellis
        // starts from the idle state like a real transmission.
        string bits = new string('0', 32) + PskVaricode.EncodeText("CQ DE KE4CON") + new string('0', 32);

        // Convolutional-encode each bit to a phase shift, accumulate differentially into
        // the carrier phase, and emit the per-symbol DIFFERENTIAL vector (ideal, noise-free).
        var enc = new PskConvolutionalCode();
        var diffs = new List<Complex>();
        foreach (char c in bits)
        {
            int q = enc.EncodeBit(c - '0');
            diffs.Add(QuadrantVector[q]); // the differential shift this symbol
        }

        List<int> decoded = QpskViterbi.Decode(diffs);

        // Reassemble the decoded bits into text and confirm the message survived the
        // convolutional-code + Viterbi round-trip.
        var dec = new PskVaricode.BitDecoder();
        var sb = new StringBuilder();
        foreach (int b in decoded) sb.Append(dec.Push(b));

        Assert.Contains("CQ DE KE4CON", sb.ToString());
    }

    [Fact]
    public void Viterbi_CorrectsAnOccasionalWrongSymbol()
    {
        // The whole point of QPSK31: FEC. Flip a couple of symbols to a wrong phase and
        // confirm the Viterbi decoder still recovers the text.
        string bits = new string('0', 32) + PskVaricode.EncodeText("TEST DE KE4CON") + new string('0', 32);
        var enc = new PskConvolutionalCode();
        var diffs = new List<Complex>();
        foreach (char c in bits) diffs.Add(QuadrantVector[enc.EncodeBit(c - '0')]);

        // Corrupt a few scattered symbols (rotate 90deg) — well within what a
        // constraint-5 code corrects when errors are sparse.
        for (int i = 60; i < diffs.Count; i += 37)
            diffs[i] = diffs[i] * new Complex(0, 1);

        List<int> decoded = QpskViterbi.Decode(diffs);
        var dec = new PskVaricode.BitDecoder();
        var sb = new StringBuilder();
        foreach (int b in decoded) sb.Append(dec.Push(b));

        Assert.Contains("TEST DE KE4CON", sb.ToString());
    }
}

public class QpskAudioTests
{
    [Theory]
    [InlineData(44100)]
    [InlineData(48000)]
    public void ModulateThenDecode_RoundTrips_QPSK(int sampleRate)
    {
        const string msg = "CQ CQ DE KE4CON K";
        float[] audio = PskModulator.Modulate(msg, PskProfile.Qpsk31, sampleRate, idleBits: 64);
        string decoded = PskDecoder.Decode(audio, PskProfile.Qpsk31, sampleRate);
        Assert.Contains(msg, decoded);
    }

    [Theory]
    [InlineData(3.0)]
    [InlineData(-3.0)]
    public void Decode_PullsInASmallCarrierOffset_QPSK(double offsetHz)
    {
        // QPSK's 4th-power AFC discriminator is unambiguous only within +/-1/8 cycle/symbol
        // (~3.9 Hz at 31.25 baud) — half BPSK's pull-in. Measured: clean lock to +/-3.5 Hz,
        // aliases at 4.0 Hz. +/-3 Hz is the stable regression guard. Operators always lead
        // in, so a short "CQ " acquisition preamble is realistic.
        const string msg = "CQ TEST DE KE4CON";
        int sr = 44100;
        var shifted = PskProfile.Qpsk31 with { CenterFrequencyHz = PskProfile.Qpsk31.CenterFrequencyHz + offsetHz };
        float[] audio = PskModulator.Modulate(msg, shifted, sr, idleBits: 96);

        // Decoder is tuned to the nominal center; its AFC must pull in the offset.
        string decoded = PskDecoder.Decode(audio, PskProfile.Qpsk31, sr);
        Assert.Contains("DE KE4CON", decoded);
    }
}

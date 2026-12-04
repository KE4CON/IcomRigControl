using IcomRigControl.CivEngine;
using Xunit;

namespace IcomRigControl.Tests;

public class PskVaricodeTests
{
    [Theory]
    // Well-known anchors of the G3PLX alphabet (cross-checked vs psk31.cod + Wikipedia).
    [InlineData(' ', "1")]
    [InlineData('e', "11")]
    [InlineData('t', "101")]
    [InlineData('o', "111")]
    [InlineData('a', "1011")]
    [InlineData('\n', "11101")]
    [InlineData('\r', "11111")]
    [InlineData('\0', "1010101011")]
    public void Encode_MatchesKnownVaricode(char c, string bits)
    {
        Assert.Equal(bits, PskVaricode.Encode(c));
        Assert.Equal(c, PskVaricode.Decode(bits));
    }

    [Fact]
    public void NoCode_ContainsDoubleZero_OrLeadingTrailingZero()
    {
        // The defining property: a valid code never contains "00" and starts and ends
        // with '1'. That's what lets a bare "00" separate characters.
        foreach (string code in PskVaricode.Codes)
        {
            Assert.DoesNotContain("00", code);
            Assert.StartsWith("1", code);
            Assert.EndsWith("1", code);
        }
    }

    [Fact]
    public void AllCodes_AreUnique()
    {
        var seen = new HashSet<string>();
        foreach (string code in PskVaricode.Codes)
            Assert.True(seen.Add(code), $"duplicate varicode: {code}");
    }

    [Fact]
    public void EncodeText_AppendsDelimiterPerCharacter()
    {
        // "et" -> 'e'(11) + "00" + 't'(101) + "00"
        Assert.Equal("1100" + "10100", PskVaricode.EncodeText("et"));
    }
}

public class PskDecoderRoundTripTests
{
    [Theory]
    [InlineData(44100)]
    [InlineData(48000)]
    public void ModulateThenDecode_RoundTrips(int sampleRate)
    {
        const string message = "CQ CQ DE KE4CON KE4CON";
        float[] audio = PskModulator.Modulate(message, PskProfile.Bpsk31, sampleRate);
        string decoded = PskDecoder.Decode(audio, PskProfile.Bpsk31, sampleRate);
        Assert.Contains(message, decoded);
    }

    [Fact]
    public void ModulateThenDecode_MixedCaseAndFigures()
    {
        const string message = "Rst 599 de Ke4con/p qth IL";
        float[] audio = PskModulator.Modulate(message, PskProfile.Bpsk31, 44100);
        string decoded = PskDecoder.Decode(audio, PskProfile.Bpsk31, 44100);
        Assert.Contains(message, decoded);
    }

    public static IEnumerable<object[]> Speeds() => new[]
    {
        new object[] { 31.25 },
        new object[] { 62.5 },   // PSK63
        new object[] { 125.0 },  // PSK125
    };

    [Theory]
    [MemberData(nameof(Speeds))]
    // The same engine, baud-parameterized: PSK63 and PSK125 are PSK31 at 2x/4x the symbol
    // rate. Everything in the modulator/decoder scales with samples-per-symbol, so this
    // confirms (not assumes) that the higher speeds round-trip at both sample rates.
    public void ModulateThenDecode_RoundTrips_AtEachSpeed(double baud)
    {
        const string message = "CQ CQ DE KE4CON";
        foreach (int sampleRate in new[] { 44100, 48000 })
        {
            var profile = new PskProfile(1000, baud);
            float[] audio = PskModulator.Modulate(message, profile, sampleRate);
            string decoded = PskDecoder.Decode(audio, profile, sampleRate);
            Assert.Contains(message, decoded);
        }
    }

    [Theory]
    // Simulate the operator being tuned off center: modulate at a shifted audio center
    // and decode at the nominal 1000 Hz, so the decoder sees a real carrier offset.
    // This verifies the AFC converges AND that its correction sign is right in BOTH
    // directions (can't be checked by a zero-offset round-trip, so it's tested here).
    // Measured clean pull-in is ~+/-6 Hz (hard aliasing limit ~+/-7.8 Hz at 31.25 baud);
    // right at the edge the idle->data transient is non-monotonic, so this regression
    // guard asserts a solidly-inside +/-4 Hz in both directions. A larger offset is
    // beyond any PSK31 AFC and the operator retunes (the waterfall makes that easy).
    [InlineData(1004)]
    [InlineData(996)]
    public void ModulateThenDecode_WithCarrierOffset_AfcRecovers(double offsetCenterHz)
    {
        const string message = "TEST DE KE4CON";
        var offset = new PskProfile(offsetCenterHz, PskProfile.Bpsk31.BaudRate);
        // A longer idle preamble gives the AFC time to lock before the text, as a real
        // station's idle does. A "CQ " lead-in absorbs the last of the acquisition
        // transient — exactly as a real operator always leads in rather than sending a
        // bare first character — so the payload itself decodes cleanly.
        float[] audio = PskModulator.Modulate("CQ " + message, offset, 44100, idleBits: 64);
        string decoded = PskDecoder.Decode(audio, PskProfile.Bpsk31, 44100, afc: true);
        Assert.Contains(message, decoded);
    }
}

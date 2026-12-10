using IcomRigControl.CivEngine;
using Xunit;

namespace IcomRigControl.Tests;

public class BcdCodecTests
{
    [Theory]
    [InlineData(14_074_000,  new byte[] { 0x00, 0x40, 0x07, 0x14, 0x00 })]
    [InlineData(7_200_000,   new byte[] { 0x00, 0x00, 0x20, 0x07, 0x00 })]
    [InlineData(144_200_000, new byte[] { 0x00, 0x00, 0x20, 0x44, 0x01 })]
    [InlineData(1_000_000,   new byte[] { 0x00, 0x00, 0x00, 0x01, 0x00 })]
    [InlineData(0,           new byte[] { 0x00, 0x00, 0x00, 0x00, 0x00 })]
    public void EncodeFrequency_ReturnsCorrectBcd(long hz, byte[] expected)
    {
        var result = BcdCodec.EncodeFrequency(hz);
        Assert.Equal(expected, result);
    }

    // The eight selectable Center-mode scope ± half-spans and their 6-byte
    // field (a fixed 0x00 pad byte + the standard 5-byte little-endian frequency
    // BCD), grounded nibble-by-nibble on the IC-705 CI-V reference p.28
    // "Command formats" diagram (six circled bytes ①..⑥).
    [Theory]
    [InlineData(2_500,   new byte[] { 0x00, 0x00, 0x25, 0x00, 0x00, 0x00 })]
    [InlineData(5_000,   new byte[] { 0x00, 0x00, 0x50, 0x00, 0x00, 0x00 })]
    [InlineData(10_000,  new byte[] { 0x00, 0x00, 0x00, 0x01, 0x00, 0x00 })]
    [InlineData(25_000,  new byte[] { 0x00, 0x00, 0x50, 0x02, 0x00, 0x00 })]
    [InlineData(50_000,  new byte[] { 0x00, 0x00, 0x00, 0x05, 0x00, 0x00 })]
    [InlineData(100_000, new byte[] { 0x00, 0x00, 0x00, 0x10, 0x00, 0x00 })]
    [InlineData(250_000, new byte[] { 0x00, 0x00, 0x00, 0x25, 0x00, 0x00 })]
    [InlineData(500_000, new byte[] { 0x00, 0x00, 0x00, 0x50, 0x00, 0x00 })]
    public void EncodeScopeSpanHz_MatchesReferenceVectors(long hz, byte[] expected)
    {
        Assert.Equal(expected, BcdCodec.EncodeScopeSpanHz(hz));
        Assert.Equal(hz, BcdCodec.DecodeScopeSpanHz(expected));
    }

    [Theory]
    [InlineData(2_500)]
    [InlineData(25_000)]
    [InlineData(500_000)]
    public void ScopeSpan_RoundTrips(long hz)
    {
        Assert.Equal(hz, BcdCodec.DecodeScopeSpanHz(BcdCodec.EncodeScopeSpanHz(hz)));
    }

    [Theory]
    [InlineData(new byte[] { 0x00, 0x40, 0x07, 0x14, 0x00 }, 14_074_000)]
    [InlineData(new byte[] { 0x00, 0x00, 0x20, 0x07, 0x00 }, 7_200_000)]
    [InlineData(new byte[] { 0x00, 0x00, 0x20, 0x44, 0x01 }, 144_200_000)]
    [InlineData(new byte[] { 0x00, 0x00, 0x00, 0x01, 0x00 }, 1_000_000)]
    [InlineData(new byte[] { 0x00, 0x00, 0x00, 0x00, 0x00 }, 0)]
    public void DecodeFrequency_ReturnsCorrectHz(byte[] bcd, long expectedHz)
    {
        var result = BcdCodec.DecodeFrequency(bcd);
        Assert.Equal(expectedHz, result);
    }

    [Theory]
    [InlineData(14_074_000)]
    [InlineData(7_200_000)]
    [InlineData(50_313_000)]
    [InlineData(144_200_000)]
    public void RoundTrip_EncodeDecodeReturnsOriginal(long hz)
    {
        var encoded = BcdCodec.EncodeFrequency(hz);
        var decoded = BcdCodec.DecodeFrequency(encoded);
        Assert.Equal(hz, decoded);
    }

    // Scope reference level (command 27 19), grounded on the IC-705 CI-V ref p.27:
    // 4-byte field [00][10dB|1dB][0.1dB|0][sign], 00=+/01=-.
    [Theory]
    [InlineData(12.5, new byte[] { 0x00, 0x12, 0x50, 0x00 })]
    [InlineData(-20.0, new byte[] { 0x00, 0x20, 0x00, 0x01 })]
    [InlineData(0.0, new byte[] { 0x00, 0x00, 0x00, 0x00 })]
    [InlineData(5.5, new byte[] { 0x00, 0x05, 0x50, 0x00 })]
    [InlineData(-0.5, new byte[] { 0x00, 0x00, 0x50, 0x01 })]
    public void EncodeScopeRefLevel_MatchesReferenceVectors(double db, byte[] expected)
    {
        Assert.Equal(expected, BcdCodec.EncodeScopeRefLevel(db));
        Assert.Equal(db, BcdCodec.DecodeScopeRefLevel(expected), precision: 1);
    }

    [Fact]
    public void EncodeScopeRefLevel_ClampsAndSnapsToHalfDbGrid()
    {
        // Out of range clamps to +/-20.0; a value off the 0.5 grid snaps.
        Assert.Equal(new byte[] { 0x00, 0x20, 0x00, 0x00 }, BcdCodec.EncodeScopeRefLevel(99.0));
        Assert.Equal(new byte[] { 0x00, 0x20, 0x00, 0x01 }, BcdCodec.EncodeScopeRefLevel(-99.0));
        Assert.Equal(new byte[] { 0x00, 0x02, 0x50, 0x00 }, BcdCodec.EncodeScopeRefLevel(2.7)); // -> 2.5 (nearest 0.5)
    }

    [Theory]
    [InlineData(-20.0)]
    [InlineData(-7.5)]
    [InlineData(0.0)]
    [InlineData(5.5)]
    [InlineData(20.0)]
    public void ScopeRefLevel_RoundTrips(double db)
        => Assert.Equal(db, BcdCodec.DecodeScopeRefLevel(BcdCodec.EncodeScopeRefLevel(db)), precision: 1);

    // Scope edge/centre frequency inside the 27 00 header: standard 5-byte LE BCD,
    // but a 0xF in the 1 GHz nibble (top) marks a NEGATIVE lower edge (ref p.26).
    [Fact]
    public void DecodeScopeEdgeFrequency_PositiveEdge()
    {
        // 14.100 MHz -> 00 00 10 14 00 (same LE BCD as the DecodeFrequency vectors)
        Assert.Equal(14_100_000, BcdCodec.DecodeScopeEdgeFrequency(new byte[] { 0x00, 0x00, 0x10, 0x14, 0x00 }));
    }

    [Fact]
    public void DecodeScopeEdgeFrequency_NegativeEdge_FlaggedByF()
    {
        // The 0xF in the top nibble is a sign flag, not a digit: magnitude 100 kHz
        // (00 00 10 00 F0) reads as -100 kHz.
        Assert.Equal(-100_000, BcdCodec.DecodeScopeEdgeFrequency(new byte[] { 0x00, 0x00, 0x10, 0x00, 0xF0 }));
    }

    // RIT / delta-TX offset (command 21 00): 2 little-endian BCD bytes (Hz magnitude)
    // + sign byte (00=+, 01=-). Vectors grounded on the IC-705/7300MK2/7300 references.
    [Theory]
    [InlineData(1230, new byte[] { 0x30, 0x12, 0x00 })]  // +1.23 kHz
    [InlineData(-50, new byte[] { 0x50, 0x00, 0x01 })]   // -50 Hz
    [InlineData(9999, new byte[] { 0x99, 0x99, 0x00 })]  // max +
    [InlineData(0, new byte[] { 0x00, 0x00, 0x00 })]     // zero
    [InlineData(-9999, new byte[] { 0x99, 0x99, 0x01 })] // max -
    public void EncodeRitOffset_MatchesGroundedVectors(int hz, byte[] expected)
        => Assert.Equal(expected, BcdCodec.EncodeRitOffset(hz));

    [Theory]
    [InlineData(1230)]
    [InlineData(-50)]
    [InlineData(9999)]
    [InlineData(-9999)]
    [InlineData(0)]
    [InlineData(10)]
    public void RitOffset_RoundTrips(int hz)
        => Assert.Equal(hz, BcdCodec.DecodeRitOffset(BcdCodec.EncodeRitOffset(hz)));

    [Fact]
    public void EncodeRitOffset_ClampsBeyondRange()
        => Assert.Equal(new byte[] { 0x99, 0x99, 0x00 }, BcdCodec.EncodeRitOffset(15000));
}

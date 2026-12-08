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
}

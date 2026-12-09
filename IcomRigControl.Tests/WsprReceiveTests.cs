using System;
using IcomRigControl.CivEngine;
using Xunit;

namespace IcomRigControl.Tests;

/// <summary>
/// WSPR receive: the Fano decoder, message unpack, and the full audio decode chain. The strongest
/// check is a round-trip through our own encoder/modulator (which are themselves grounded + verified
/// against published WSJT-X vectors), so a correct inverse here proves the decoder matches WSJT-X's
/// symbol/bit conventions — plus a direct unpack of the known W8ZLW vector and a noise-tolerance /
/// noise-rejection pair.
/// </summary>
public class WsprUnpackTests
{
    [Theory]
    [InlineData("W8ZLW", "AA00", 3)]
    [InlineData("K1ABC", "FN42", 37)]
    [InlineData("9H1SIX", "JM75", 37)]
    public void Unpack_ReversesThePackedBytes(string call, string grid, int power)
    {
        byte[] data = WsprEncoder.PackMessageBytes(call, grid, power);
        WsprMessage? msg = WsprMessageUnpack.Unpack(data);
        Assert.NotNull(msg);
        Assert.Equal(call, msg!.Callsign);
        Assert.Equal(grid, msg.Grid);
        Assert.Equal(power, msg.PowerDbm);
    }

    [Fact]
    public void UnpackGridPower_RecoversFN42AndPower()
    {
        // m for "FN42" @ 37 dBm, built the same way the encoder does.
        uint m = WsprEncoder.PackGrid4Power("FN42", 37);
        var g = WsprMessageUnpack.UnpackGridPower(m);
        Assert.NotNull(g);
        Assert.Equal("FN42", g!.Value.Grid);
        Assert.Equal(37, g.Value.Power);
    }
}

public class WsprFanoDecoderTests
{
    // Feed the decoder IDEAL soft symbols derived straight from the encoder's channel symbols
    // (bit 1 → 255, bit 0 → 0), isolating Fano + de-interleave + unpack from any DSP.
    [Theory]
    [InlineData("W8ZLW", "AA00", 3)]
    [InlineData("K1ABC", "FN42", 37)]
    [InlineData("G4JNT", "IO90", 30)]
    public void FanoDecode_OfIdealSoftSymbols_RecoversMessage(string call, string grid, int power)
    {
        byte[] symbols = WsprEncoder.Encode(call, grid, power); // air order, 0-3

        // Air-order soft code bits: the code bit is the high bit of each channel symbol.
        var air = new byte[WsprProfile.SymbolCount];
        for (int i = 0; i < symbols.Length; i++)
            air[i] = (byte)((symbols[i] >> 1) == 1 ? 255 : 0);

        byte[] code = WsprReceiver.Deinterleave(air);
        Assert.True(WsprFanoDecoder.Decode(code, out byte[] data, out _));

        WsprMessage? msg = WsprMessageUnpack.Unpack(data);
        Assert.NotNull(msg);
        Assert.Equal($"{call} {grid} {power}", msg!.ToString());
    }
}

public class WsprReceiverTests
{
    [Theory]
    [InlineData(12000)]
    [InlineData(48000)]
    public void Decode_CleanModulatorOutput_RoundTrips(int sampleRate)
    {
        var profile = new WsprProfile(1500.0);
        float[] audio = WsprModulator.Transmit("K1ABC", "FN42", 37, profile, sampleRate);

        WsprDecode? d = WsprReceiver.Decode(audio, sampleRate, profile,
            freqSearchHz: 5.0, dtSearchSeconds: 0.0);

        Assert.NotNull(d);
        Assert.Equal("K1ABC FN42 37", d!.Message.ToString());
        Assert.Equal(0, d.SymbolErrors);
        Assert.InRange(d.DtSeconds, 0.0, 0.05);
    }

    [Fact]
    public void Decode_FindsAFrequencyOffset()
    {
        const int sr = 12000;
        // Transmit two tone-spacings above the decoder's nominal base.
        double offset = 2 * WsprProfile.ToneSpacingHz;
        float[] audio = WsprModulator.Transmit("W8ZLW", "AA00", 3, new WsprProfile(1500.0 + offset), sr);

        WsprDecode? d = WsprReceiver.Decode(audio, sr, new WsprProfile(1500.0),
            freqSearchHz: 10.0, dtSearchSeconds: 0.0);

        Assert.NotNull(d);
        Assert.Equal("W8ZLW AA00 3", d!.Message.ToString());
        Assert.InRange(d.BaseFrequencyHz, 1500.0 + offset - 0.5, 1500.0 + offset + 0.5);
    }

    [Fact]
    public void Decode_FindsATimeOffset()
    {
        const int sr = 12000;
        var profile = new WsprProfile(1500.0);
        int spp = (int)Math.Round(sr * WsprProfile.SymbolSeconds);
        float[] body = WsprModulator.Transmit("K1ABC", "FN42", 37, profile, sr);

        // Prepend exactly one symbol of silence so the true start is a coarse-grid candidate.
        var audio = new float[spp + body.Length];
        Array.Copy(body, 0, audio, spp, body.Length);

        WsprDecode? d = WsprReceiver.Decode(audio, sr, profile,
            freqSearchHz: 5.0, dtSearchSeconds: 1.0);

        Assert.NotNull(d);
        Assert.Equal("K1ABC FN42 37", d!.Message.ToString());
        Assert.InRange(d.DtSeconds, WsprProfile.SymbolSeconds - 0.05, WsprProfile.SymbolSeconds + 0.05);
    }

    [Fact]
    public void Decode_SurvivesModerateNoise()
    {
        const int sr = 12000;
        var profile = new WsprProfile(1500.0);
        float[] audio = WsprModulator.Transmit("K1ABC", "FN42", 37, profile, sr, amplitude: 0.5);

        var rng = new Random(20261208);
        for (int i = 0; i < audio.Length; i++)
            audio[i] += (float)(0.15 * Gaussian(rng));

        WsprDecode? d = WsprReceiver.Decode(audio, sr, profile,
            freqSearchHz: 5.0, dtSearchSeconds: 0.0);

        Assert.NotNull(d);
        Assert.Equal("K1ABC FN42 37", d!.Message.ToString());
    }

    [Fact]
    public void Decode_PureNoise_DoesNotFalseDecode()
    {
        const int sr = 12000;
        int spp = (int)Math.Round(sr * WsprProfile.SymbolSeconds);
        var audio = new float[spp * WsprProfile.SymbolCount];
        var rng = new Random(777);
        for (int i = 0; i < audio.Length; i++)
            audio[i] = (float)(0.5 * Gaussian(rng));

        WsprDecode? d = WsprReceiver.Decode(audio, sr, new WsprProfile(1500.0),
            freqSearchHz: 5.0, dtSearchSeconds: 0.0);

        Assert.Null(d);
    }

    private static double Gaussian(Random rng)
    {
        double u1 = 1.0 - rng.NextDouble();
        double u2 = 1.0 - rng.NextDouble();
        return Math.Sqrt(-2.0 * Math.Log(u1)) * Math.Cos(2.0 * Math.PI * u2);
    }
}

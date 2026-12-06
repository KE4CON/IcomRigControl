using System;
using System.IO;
using IcomRigControl.Services;
using Xunit;

namespace IcomRigControl.Tests;

public class WavAudioTests
{
    [Theory]
    [InlineData(44100)]
    [InlineData(48000)]
    [InlineData(11025)]
    public void WriteThenRead_RoundTrips(int rate)
    {
        var src = new float[2000];
        for (int i = 0; i < src.Length; i++) src[i] = (float)Math.Sin(2 * Math.PI * 600 * i / rate) * 0.8f;

        string path = Path.Combine(Path.GetTempPath(), $"vk_{Guid.NewGuid():N}.wav");
        try
        {
            WavAudio.WriteFloatMono(path, src, rate);
            var pcm = WavAudio.ReadPcm16Mono(path);

            Assert.Equal(rate, pcm.SampleRateHz);
            Assert.Equal(src.Length, pcm.Samples.Length);
            // 16-bit quantization step is ~3e-5; an absolute tolerance avoids xUnit's
            // rounding-boundary artifact (a value near x.xxx5 can round either way).
            for (int i = 0; i < src.Length; i++)
                Assert.True(Math.Abs(src[i] - pcm.Samples[i]) < 1e-3,
                    $"sample {i}: {src[i]} vs {pcm.Samples[i]}");
        }
        finally { File.Delete(path); }
    }

    [Fact]
    public void ToPcm16_ClampsOutOfRange()
    {
        var o = WavAudio.ToPcm16(new[] { 2.0f, -2.0f, 0f });
        Assert.Equal(32767, o[0]);
        Assert.Equal(-32767, o[1]);
        Assert.Equal(0, o[2]);
    }

    [Fact]
    public void Parse_ToleratesExtraChunksAndFindsData()
    {
        // Build a WAV with a LIST chunk between fmt and data; the parser must skip it.
        using var ms = new MemoryStream();
        using (var w = new BinaryWriter(ms, System.Text.Encoding.ASCII, leaveOpen: true))
        {
            short channels = 1, bits = 16, fmt = 1;
            int rate = 44100;
            short[] data = { 100, -200, 300 };
            int dataBytes = data.Length * 2;
            int listBytes = 4;

            w.Write("RIFF"u8.ToArray());
            w.Write(4 + (8 + 16) + (8 + listBytes) + (8 + dataBytes));
            w.Write("WAVE"u8.ToArray());
            w.Write("fmt "u8.ToArray()); w.Write(16);
            w.Write(fmt); w.Write(channels); w.Write(rate);
            w.Write(rate * channels * bits / 8); w.Write((short)(channels * bits / 8)); w.Write(bits);
            w.Write("LIST"u8.ToArray()); w.Write(listBytes); w.Write(new byte[listBytes]);
            w.Write("data"u8.ToArray()); w.Write(dataBytes);
            foreach (var s in data) w.Write(s);
        }

        var pcm = WavAudio.ParsePcm16Mono(ms.ToArray());
        Assert.Equal(44100, pcm.SampleRateHz);
        Assert.Equal(3, pcm.Samples.Length);
        Assert.Equal(100 / 32768f, pcm.Samples[0], 5);
    }

    [Fact]
    public void Parse_RejectsNonWav()
    {
        Assert.Throws<InvalidDataException>(() => WavAudio.ParsePcm16Mono(new byte[] { 1, 2, 3, 4 }));
    }
}

using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using IcomRigControl.Services;
using Xunit;

namespace IcomRigControl.Tests;

/// <summary>
/// Engine-side tests for per-QSO transcription (Wave 5c): the pure resampler, the
/// in-memory WAV builder, the model store's local-file path, and the resilient
/// orchestration via a fake transcriber. The real Whisper engine (WhisperTranscriber)
/// is not exercised here — it needs native libs + a model download and is
/// non-deterministic; the fake proves the orchestration instead.
/// </summary>
public class TranscriptionEngineTests
{
    // --- AudioResampler -----------------------------------------------------

    [Fact]
    public void Resample_SameRate_ReturnsEqualCopy()
    {
        var src = new float[] { 0.1f, -0.2f, 0.3f };
        var o = AudioResampler.Resample(src, 16000, 16000);
        Assert.NotSame(src, o);
        Assert.Equal(src, o);
    }

    [Fact]
    public void Resample_Empty_ReturnsEmpty()
    {
        Assert.Empty(AudioResampler.Resample(Array.Empty<float>(), 11025, 16000));
    }

    [Fact]
    public void Resample_11025To16000_HasExpectedLength()
    {
        var src = new float[11025];              // 1 second at 11.025 kHz
        var o = AudioResampler.Resample(src, 11025, 16000);
        long expected = (long)Math.Round(11025 * 16000.0 / 11025); // == 16000
        Assert.Equal(expected, o.Length);
    }

    [Fact]
    public void Resample_LinearRamp_IsInterpolatedExactly()
    {
        // Linear interpolation of a linear ramp is exact, so we can check values.
        var ramp = new float[100];
        for (int i = 0; i < ramp.Length; i++) ramp[i] = i;

        var o = AudioResampler.Resample(ramp, 100, 200); // 2x upsample
        // Output i maps to src position i*(100/200)=i/2, value = i/2 on the ramp.
        for (int i = 0; i < 20; i++)
            Assert.True(Math.Abs(o[i] - i / 2.0f) < 1e-4, $"out[{i}]={o[i]} expected {i / 2.0f}");
    }

    // --- WavWriter.BuildWavBytes -------------------------------------------

    [Theory]
    [InlineData(16000)]
    [InlineData(11025)]
    public void BuildWavBytes_RoundTripsThroughWavAudio(int rate)
    {
        var samples = new float[500];
        for (int i = 0; i < samples.Length; i++)
            samples[i] = (float)Math.Sin(2 * Math.PI * 440 * i / rate) * 0.7f;

        byte[] wav = WavWriter.BuildWavBytes(WavAudio.ToPcm16(samples), rate);
        var pcm = WavAudio.ParsePcm16Mono(wav);

        Assert.Equal(rate, pcm.SampleRateHz);
        Assert.Equal(samples.Length, pcm.Samples.Length);
        for (int i = 0; i < samples.Length; i++)
            Assert.True(Math.Abs(samples[i] - pcm.Samples[i]) < 1e-3);
    }

    // --- WhisperModelStore --------------------------------------------------

    [Fact]
    public void ModelStore_ExistingModelPath_NullWhenAbsent_PathWhenPresent()
    {
        string dir = Path.Combine(Path.GetTempPath(), $"wm_{Guid.NewGuid():N}");
        try
        {
            var store = new WhisperModelStore(dir);
            Assert.Equal(dir, store.ModelDirectory);
            Assert.EndsWith("ggml-base.bin", store.ModelPath);
            Assert.Null(store.ExistingModelPath());

            Directory.CreateDirectory(dir);
            File.WriteAllText(store.ModelPath, "not a real model");
            Assert.Equal(store.ModelPath, store.ExistingModelPath());
        }
        finally { if (Directory.Exists(dir)) Directory.Delete(dir, true); }
    }

    [Fact]
    public async Task ModelStore_EnsureModel_ReturnsExistingFileWithoutDownload()
    {
        string dir = Path.Combine(Path.GetTempPath(), $"wm_{Guid.NewGuid():N}");
        Directory.CreateDirectory(dir);
        try
        {
            var store = new WhisperModelStore(dir);
            File.WriteAllText(store.ModelPath, "pretend model"); // already present
            string? path = await store.EnsureModelAsync();       // must NOT attempt a download
            Assert.Equal(store.ModelPath, path);
        }
        finally { Directory.Delete(dir, true); }
    }

    // --- TranscriptionService (orchestration, via a fake transcriber) -------

    private sealed class FakeTranscriber : ITranscriber
    {
        private readonly Func<float[], string?> _f;
        public float[]? LastSamples { get; private set; }
        public FakeTranscriber(Func<float[], string?> f) => _f = f;
        public Task<string?> TranscribeAsync(float[] s, CancellationToken ct = default)
        {
            LastSamples = s;
            return Task.FromResult(_f(s));
        }
    }

    private static string WriteTempWav(float[] samples, int rate)
    {
        string path = Path.Combine(Path.GetTempPath(), $"ts_{Guid.NewGuid():N}.wav");
        WavAudio.WriteFloatMono(path, samples, rate);
        return path;
    }

    [Fact]
    public async Task Transcribe_ResamplesTo16kAndReturnsTrimmedText()
    {
        var fake = new FakeTranscriber(_ => "  KE4CON this is a test  ");
        var svc = new TranscriptionService(fake);

        string path = WriteTempWav(new float[11025], 11025); // 1 s @ 11.025 kHz
        try
        {
            string? text = await svc.TranscribeFileAsync(path);
            Assert.Equal("KE4CON this is a test", text); // trimmed

            // The transcriber must have received 16 kHz-rate samples.
            long expected = (long)Math.Round(11025 * 16000.0 / 11025);
            Assert.NotNull(fake.LastSamples);
            Assert.Equal(expected, fake.LastSamples!.Length);
        }
        finally { File.Delete(path); }
    }

    [Fact]
    public async Task Transcribe_MissingFile_ReturnsNull()
    {
        var svc = new TranscriptionService(new FakeTranscriber(_ => "x"));
        Assert.Null(await svc.TranscribeFileAsync(Path.Combine(Path.GetTempPath(), "nope_xyz.wav")));
        Assert.Null(await svc.TranscribeFileAsync(null));
        Assert.Null(await svc.TranscribeFileAsync(""));
    }

    [Fact]
    public async Task Transcribe_WhitespaceResult_ReturnsNull()
    {
        var svc = new TranscriptionService(new FakeTranscriber(_ => "   "));
        string path = WriteTempWav(new float[800], 11025);
        try { Assert.Null(await svc.TranscribeFileAsync(path)); }
        finally { File.Delete(path); }
    }

    [Fact]
    public async Task Transcribe_TranscriberThrows_NeverThrows_ReturnsNull()
    {
        var svc = new TranscriptionService(new FakeTranscriber(_ => throw new InvalidOperationException("boom")));
        string path = WriteTempWav(new float[800], 11025);
        try { Assert.Null(await svc.TranscribeFileAsync(path)); }
        finally { File.Delete(path); }
    }
}

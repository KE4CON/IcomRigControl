using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using IcomRigControl.CivEngine;
using IcomRigControl.Services;
using Xunit;

namespace IcomRigControl.Tests;

/// <summary>
/// Off-air SSTV receive: the receiver must find the VIS header itself (mode is NOT told to it),
/// decode the picture through per-line sync snapping, and do so even when the signal arrives
/// after lead-in silence/noise. These feed the transmit modulator's own output back through the
/// receiver — the mirror of the known-timing round-trip in SstvTests, but with acquisition.
/// </summary>
public class SstvReceiveTests
{
    private static SstvImage Solid(int w, int h, int r, int g, int b)
    {
        var img = new SstvImage(w, h);
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
                img.SetPixel(x, y, r, g, b);
        return img;
    }

    private static (double R, double G, double B) BlockAverage(SstvImage img)
    {
        int x0 = img.Width / 4, x1 = img.Width * 3 / 4;
        int y0 = img.Height / 4, y1 = img.Height * 3 / 4;
        double r = 0, g = 0, b = 0; int n = 0;
        for (int y = y0; y < y1; y++)
            for (int x = x0; x < x1; x++)
            {
                var (pr, pg, pb) = img.GetPixel(x, y);
                r += pr; g += pg; b += pb; n++;
            }
        return (r / n, g / n, b / n);
    }

    // Prepend lead-in silence so the VIS doesn't start at sample 0 (the real off-air case).
    private static float[] WithLeadSilence(float[] body, int leadSamples)
    {
        var outp = new float[leadSamples + body.Length];
        Array.Copy(body, 0, outp, leadSamples, body.Length);
        return outp;
    }

    [Theory]
    [InlineData(SstvModeId.MartinM1, 44)]
    [InlineData(SstvModeId.ScottieS1, 60)]
    [InlineData(SstvModeId.Robot36, 8)]
    public void VisDetector_FindsTheModeAndScanStart_AfterSilence(SstvModeId id, int expectedVis)
    {
        const int fs = 44100;
        var mode = SstvMode.Get(id);
        float[] body = SstvModulator.Modulate(Solid(mode.Width, mode.Lines, 120, 120, 120), id, fs);
        int lead = (int)(0.4 * fs);
        float[] audio = WithLeadSilence(body, lead);

        var vis = SstvVisDecoder.Detect(audio, fs);
        Assert.True(vis.Found, "VIS header should be detected");
        Assert.Equal(id, vis.Mode);
        Assert.Equal(expectedVis, vis.VisCode);

        // Scan start is right after the 0.910 s VIS header, i.e. ~lead + 0.910 s (±5 ms frame step).
        int expected = lead + (int)Math.Round(SstvDemodulator.VisHeaderSeconds * fs);
        Assert.InRange(vis.ScanStartSample, expected - fs / 100, expected + fs / 100);
    }

    [Theory]
    [InlineData(SstvModeId.MartinM1, 44100)]
    [InlineData(SstvModeId.ScottieS1, 48000)]
    [InlineData(SstvModeId.Robot36, 48000)]
    public void Receiver_AutoDetectsMode_AndRecoversImage_WithoutBeingTold(SstvModeId id, int fs)
    {
        var mode = SstvMode.Get(id);
        int tol = mode.IsColorYRyBy ? 18 : 10; // looser than the known-timing test: acquisition + snap
        foreach (var (r, g, b) in new[] { (0, 0, 0), (255, 255, 255), (210, 40, 40), (40, 200, 50), (40, 50, 210) })
        {
            float[] body = SstvModulator.Modulate(Solid(mode.Width, mode.Lines, r, g, b), id, fs);
            float[] audio = WithLeadSilence(body, (int)(0.33 * fs));

            var res = SstvReceiver.Decode(audio, fs);
            Assert.True(res.Found, "mode should be auto-detected");
            Assert.Equal(id, res.Mode);
            Assert.Equal(mode.Lines, res.LinesDecoded);
            Assert.NotNull(res.Image);

            var (dr, dg, db) = BlockAverage(res.Image!);
            Assert.InRange(dr, r - tol, r + tol);
            Assert.InRange(dg, g - tol, g + tol);
            Assert.InRange(db, b - tol, b + tol);
        }
    }

    [Fact]
    public void Receiver_RecoversLeftToRightScanOrder_AfterAcquisition()
    {
        const int fs = 48000;
        var mode = SstvMode.MartinM1;
        var src = new SstvImage(mode.Width, mode.Lines);
        for (int y = 0; y < mode.Lines; y++)
            for (int x = 0; x < mode.Width; x++)
                src.SetPixel(x, y, 0, x * 255 / (mode.Width - 1), 0);

        float[] audio = WithLeadSilence(SstvModulator.Modulate(src, SstvModeId.MartinM1, fs), (int)(0.2 * fs));
        var res = SstvReceiver.Decode(audio, fs);

        Assert.True(res.Found);
        int midY = mode.Lines / 2;
        int gLeft = res.Image!.GetPixel(20, midY).G;
        int gMid = res.Image.GetPixel(mode.Width / 2, midY).G;
        int gRight = res.Image.GetPixel(mode.Width - 20, midY).G;
        Assert.True(gLeft < gMid && gMid < gRight, $"ramp not monotonic: {gLeft},{gMid},{gRight}");
    }

    [Fact]
    public void DecodeImage_StopsEarly_WhenAudioRunsOut()
    {
        // Only part of the image is present → the receiver decodes the lines it can and reports
        // a partial count, which is what drives the live scrolling display.
        const int fs = 44100;
        var mode = SstvMode.Robot36;
        float[] full = SstvModulator.Modulate(Solid(mode.Width, mode.Lines, 100, 150, 200), SstvModeId.Robot36, fs);
        int scanStart = (int)Math.Round(SstvDemodulator.VisHeaderSeconds * fs);

        // Keep the header + enough audio for ~40 lines.
        double perLine = mode.ImageSeconds / mode.Lines;
        int keep = scanStart + (int)Math.Round(40 * perLine * fs);
        var partial = new float[Math.Min(keep, full.Length)];
        Array.Copy(full, partial, partial.Length);

        var (img, lines) = SstvReceiver.DecodeImage(partial, fs, SstvModeId.Robot36, scanStart);
        Assert.InRange(lines, 30, mode.Lines - 1); // decoded a partial frame, not all of it
        Assert.NotNull(img);
    }

    [Fact]
    public void VisDetector_ReturnsNotFound_OnSilence()
    {
        var silence = new float[44100];
        Assert.False(SstvVisDecoder.Detect(silence, 44100).Found);
    }
}

/// <summary>
/// The live SSTV receive SERVICE: audio pushed through an IAudioCapture is buffered, the VIS is
/// locked, and a finished frame is raised with the right mode and picture. Tagged into the
/// non-parallel SerialIo collection because it runs a background processing loop on a timer.
/// </summary>
[Collection("SerialIo")]
public class SstvReceiveServiceTests
{
    [Fact]
    public async Task PushedImageAudio_RaisesCompleteFrame_WithAutoDetectedMode()
    {
        const int fs = 44100;
        var mode = SstvMode.Robot36; // shortest image, so the test audio stays small
        float[] body = SstvModulator.Modulate(SolidRobot(mode, 90, 160, 120), SstvModeId.Robot36, fs);

        // Push like real capture: first a short burst carrying the lead silence + VIS + a couple
        // seconds of lines (so the pre-lock buffer cap doesn't discard the VIS before it locks),
        // then — once the mode has locked — the rest of the image. Pushing all ~36 s at once would
        // let the pre-roll cap drop the VIS, which is exactly the streaming behavior being modeled.
        int lead = (int)(0.4 * fs);
        int split = 3 * fs; // ~3 s of body = VIS + the first lines
        short Pcm(float f) => (short)(f * 32767);

        var part1 = new short[lead + split];
        for (int i = 0; i < split; i++) part1[lead + i] = Pcm(body[i]);
        // Half a second more after the end: a sound card keeps delivering when the sender stops.
        var part2 = new short[body.Length - split + fs / 2];
        for (int i = split; i < body.Length; i++) part2[i - split] = Pcm(body[i]);

        var capture = new FakeCapture();
        var service = new SstvReceiveService(capture, sampleRateHz: fs, processIntervalMs: 40);

        var locked = new TaskCompletionSource<SstvModeId>(TaskCreationOptions.RunContinuationsAsynchronously);
        var done = new TaskCompletionSource<SstvProgress>(TaskCreationOptions.RunContinuationsAsynchronously);
        SstvModeId? detected = null;
        service.VisDetected += (_, m) => { detected = m; locked.TrySetResult(m); };
        service.ImageComplete += (_, p) => done.TrySetResult(p);

        service.Start();
        capture.Push(part1);

        var lockedOk = await Task.WhenAny(locked.Task, Task.Delay(TimeSpan.FromSeconds(5)));
        Assert.True(lockedOk == locked.Task, "the VIS header should be detected and locked");

        capture.Push(part2);

        var completed = await Task.WhenAny(done.Task, Task.Delay(TimeSpan.FromSeconds(10)));
        Assert.True(completed == done.Task, "a full frame should be raised");

        var result = await done.Task;
        Assert.Equal(SstvModeId.Robot36, detected);
        Assert.Equal(SstvModeId.Robot36, result.Mode);
        Assert.Equal(mode.Lines, result.LinesDecoded);

        int midX = mode.Width / 2, midY = mode.Lines / 2;
        var (r, g, b) = result.Image.GetPixel(midX, midY);
        Assert.InRange(r, 90 - 20, 90 + 20);
        Assert.InRange(g, 160 - 20, 160 + 20);
        Assert.InRange(b, 120 - 20, 120 + 20);

        service.Stop();
    }

    private static SstvImage SolidRobot(SstvMode mode, int r, int g, int b)
    {
        var img = new SstvImage(mode.Width, mode.Lines);
        for (int y = 0; y < mode.Lines; y++)
            for (int x = 0; x < mode.Width; x++)
                img.SetPixel(x, y, r, g, b);
        return img;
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

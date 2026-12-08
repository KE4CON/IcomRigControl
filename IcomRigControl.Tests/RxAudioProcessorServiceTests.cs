using System;
using System.Collections.Generic;
using IcomRigControl.Services;
using Xunit;

namespace IcomRigControl.Tests;

/// <summary>
/// The live RX monitor: captured audio is shaped and written to the output (flat EQ passes
/// it, a notch removes a whistle), and auto-notch parks the notch on the loudest tone. Runs
/// off a background capture callback, so it's in the non-parallel SerialIo collection.
/// </summary>
[Collection("SerialIo")]
public class RxAudioProcessorServiceTests
{
    private const int Fs = 44100;

    private static short[] Tone(double hz, int samples, double amp = 0.5)
    {
        var x = new short[samples];
        for (int i = 0; i < samples; i++) x[i] = (short)(amp * 32767 * Math.Sin(2 * Math.PI * hz * i / Fs));
        return x;
    }

    private static double Rms(IReadOnlyList<short> x)
    {
        if (x.Count == 0) return 0;
        double sum = 0;
        for (int i = x.Count / 2; i < x.Count; i++) sum += (double)x[i] * x[i];
        int n = x.Count - x.Count / 2;
        return Math.Sqrt(sum / Math.Max(1, n)) / 32768.0;
    }

    private static RxAudioSettings Flat => new(0, 0, 0, false, 1000, false);

    [Fact]
    public void FlatEq_PassesAudioToTheOutput()
    {
        var cap = new FakeCapture();
        var outp = new FakeOutput();
        var svc = new RxAudioProcessorService(cap, outp, Fs);
        svc.Start(Flat);
        cap.Push(Tone(1000, 8000));
        svc.Stop();

        Assert.True(outp.Written.Count > 0, "audio should reach the output");
        Assert.True(Rms(outp.Written) > 0.2, "a flat EQ should pass the tone through");
    }

    [Fact]
    public void Notch_RemovesTheWhistleFromTheOutput()
    {
        var cap = new FakeCapture();
        var outp = new FakeOutput();
        var svc = new RxAudioProcessorService(cap, outp, Fs);
        svc.Start(new RxAudioSettings(0, 0, 0, NotchEnabled: true, NotchHz: 1200, NotchAuto: false));
        cap.Push(Tone(1200, 8000));
        svc.Stop();

        Assert.True(Rms(outp.Written) < 0.05, "the notch should kill the on-frequency whistle");
    }

    [Fact]
    public void AutoNotch_ParksTheNotchOnTheLoudestTone()
    {
        var cap = new FakeCapture();
        var outp = new FakeOutput();
        var svc = new RxAudioProcessorService(cap, outp, Fs);
        double moved = 0;
        svc.NotchMoved += (_, hz) => moved = hz;

        svc.Start(new RxAudioSettings(0, 0, 0, NotchEnabled: true, NotchHz: 400, NotchAuto: true));
        cap.Push(Tone(1650, 44100)); // 1 s so auto-notch's 0.5 s window fills and re-picks
        double parked = svc.CurrentNotchHz; // read before Stop() releases the equalizer
        svc.Stop();

        Assert.InRange(moved, 1630, 1670);
        Assert.InRange(parked, 1630, 1670);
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

    private sealed class FakeOutput : IAudioStreamOutput
    {
        public readonly List<short> Written = new();
        public void Start(int sampleRateHz, string? deviceName = null) { }
        public void Write(short[] pcmFrame) => Written.AddRange(pcmFrame);
        public void Stop() { }
    }
}

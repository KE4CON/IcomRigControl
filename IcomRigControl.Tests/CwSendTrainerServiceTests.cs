using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using IcomRigControl.CivEngine;
using IcomRigControl.Services;
using Xunit;

namespace IcomRigControl.Tests;

/// <summary>
/// The sound-card sending path: real CW audio pushed through the capture, then a silence, is
/// turned into keyed segments and raised as one finished attempt once the quiet window passes
/// — and those segments grade back to what was sent.
/// </summary>
[Collection("SerialIo")]
public class CwSendTrainerServiceTests
{
    [Fact]
    public async Task KeyedToneThenPause_RaisesAttempt_ThatGradesToWhatWasSent()
    {
        var capture = new FakeCapture();
        var service = new CwSendTrainerService(capture, pitchHz: 600, sampleRateHz: 44100, quietSeconds: 0.6);

        var done = new TaskCompletionSource<IReadOnlyList<CwSegment>>(TaskCreationOptions.RunContinuationsAsynchronously);
        service.AttemptFinished += (_, segs) => done.TrySetResult(segs);

        service.Start();

        // ~0.5 s lead silence (so the detector's AGC seeds on silence, not the tone), then
        // send "R" at 20 WPM, then ~1 s of silence to close the attempt.
        const int lead = 22050;
        float[] tone = CwModulator.Modulate("R", wpm: 20, pitchHz: 600, sampleRateHz: 44100);
        var pcm = new short[lead + tone.Length + 44100];
        for (int i = 0; i < tone.Length; i++) pcm[lead + i] = (short)(tone[i] * 32767);
        capture.Push(pcm);

        var completed = await Task.WhenAny(done.Task, Task.Delay(TimeSpan.FromSeconds(5)));
        Assert.True(completed == done.Task, "pausing after keying should finish an attempt");

        var segments = await done.Task;
        var result = CwSendGrader.Grade(segments, "R", initialWpm: 20);
        Assert.Equal("R", result.Decoded.Trim());
        Assert.True(result.Match);

        service.Stop();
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

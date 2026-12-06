using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using IcomRigControl.CivEngine;
using IcomRigControl.Services;
using Xunit;

namespace IcomRigControl.Tests;

/// <summary>
/// Off-air MT63 receive: the receiver must acquire a real signal (find onset + symbol timing +
/// carrier offset) and copy it, without being told where the signal starts or how far it is
/// mistuned. These feed the transmit modulator's own output back through the receiver — the
/// mirror of the known-timing round-trip in Mt63Tests, but with acquisition.
/// </summary>
public class Mt63ReceiveTests
{
    private static float[] WithLeadSilence(float[] body, int leadSamples)
    {
        var outp = new float[leadSamples + body.Length];
        Array.Copy(body, 0, outp, leadSamples, body.Length);
        return outp;
    }

    [Theory]
    [InlineData(1000, false, 44100)]
    [InlineData(1000, false, 48000)]
    [InlineData(500, false, 44100)]
    [InlineData(2000, false, 44100)]
    [InlineData(1000, true, 44100)]   // long interleave
    public void Receiver_AcquiresAndCopies_AfterSilence(int bandwidth, bool longInterleave, int fs)
    {
        var profile = new Mt63Profile(bandwidth, longInterleave);
        const string msg = "CQ DE KE4CON MT63";
        float[] body = Mt63Transmit.TextToAudio(msg, profile, fs, out _);
        float[] audio = WithLeadSilence(body, (int)(0.35 * fs));

        string decoded = Mt63Receiver.Decode(audio, profile, fs);
        Assert.Contains(msg, decoded);
    }

    // A few Hz of mistuning must be measured and corrected: transmit centered 2 Hz high, receive at
    // the nominal center, and the receiver should both report ~+2 Hz and still copy. This grounds
    // the ±SymbolRate/4 capture-range claim with a measurement rather than an assumption.
    [Fact]
    public void Receiver_MeasuresAndCorrects_CarrierOffset()
    {
        const int fs = 44100;
        const string msg = "TEST DE KE4CON";
        var txProfile = new Mt63Profile(1000, false, centerHz: 1502.0); // signal 2 Hz high
        var rxProfile = new Mt63Profile(1000, false, centerHz: 1500.0); // listen at nominal

        float[] body = Mt63Transmit.TextToAudio(msg, txProfile, fs, out _);
        float[] audio = WithLeadSilence(body, (int)(0.3 * fs));

        var rx = new Mt63Receiver(rxProfile, fs);
        var sb = new System.Text.StringBuilder();
        int chunk = fs / 2;
        for (int i = 0; i < audio.Length; i += chunk)
        {
            int n = Math.Min(chunk, audio.Length - i);
            var part = new float[n];
            Array.Copy(audio, i, part, 0, n);
            sb.Append(rx.Feed(part));
        }
        string decoded = sb.ToString();

        Assert.True(rx.IsLocked, "receiver should lock onto the mistuned signal");
        Assert.InRange(rx.CarrierOffsetHz, 1.0, 3.0); // measured the ~+2 Hz offset
        Assert.Contains(msg, decoded);
    }

    // Streaming in small chunks (the live-capture case) must copy the same as one-shot.
    [Fact]
    public void Receiver_CopiesWhenFedInChunks()
    {
        const int fs = 44100;
        var profile = new Mt63Profile(1000, false);
        const string msg = "KE4CON STREAMING";
        float[] audio = WithLeadSilence(Mt63Transmit.TextToAudio(msg, profile, fs, out _), (int)(0.3 * fs));

        var rx = new Mt63Receiver(profile, fs);
        var sb = new System.Text.StringBuilder();
        int chunk = fs / 5; // 200 ms chunks
        for (int i = 0; i < audio.Length; i += chunk)
        {
            int n = Math.Min(chunk, audio.Length - i);
            var part = new float[n];
            Array.Copy(audio, i, part, 0, n);
            sb.Append(rx.Feed(part));
        }
        Assert.Contains(msg, sb.ToString());
    }

    [Fact]
    public void Decode_ReturnsEmpty_OnSilence()
    {
        var profile = new Mt63Profile(1000, false);
        var silence = new float[44100 * 2];
        string decoded = Mt63Receiver.Decode(silence, profile, 44100);
        Assert.Equal("", decoded);
    }
}

/// <summary>
/// The live MT63 receive SERVICE: audio pushed through an IAudioCapture is buffered, the signal is
/// acquired, and decoded text + a lock event are raised. Tagged into the non-parallel SerialIo
/// collection because it runs a background processing path off the capture callback.
/// </summary>
[Collection("SerialIo")]
public class Mt63ReceiveServiceTests
{
    [Fact]
    public async Task PushedAudio_LocksAndRaisesDecodedText()
    {
        const int fs = 44100;
        var profile = new Mt63Profile(1000, false);
        const string msg = "SERVICE DE KE4CON";
        float[] body = Mt63Transmit.TextToAudio(msg, profile, fs, out _);
        var audio = new float[(int)(0.3 * fs) + body.Length];
        Array.Copy(body, 0, audio, (int)(0.3 * fs), body.Length);

        var capture = new FakeCapture();
        var service = new Mt63ReceiveService(capture, profile, fs);

        var locked = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        var text = new System.Text.StringBuilder();
        var sawMsg = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        service.LockChanged += (_, l) => { if (l) locked.TrySetResult(true); };
        service.TextDecoded += (_, t) => { lock (text) { text.Append(t); if (text.ToString().Contains(msg)) sawMsg.TrySetResult(true); } };

        service.Start();

        // Feed in 0.25 s chunks, as real capture would.
        int chunk = fs / 4;
        for (int i = 0; i < audio.Length; i += chunk)
        {
            int n = Math.Min(chunk, audio.Length - i);
            var part = new short[n];
            for (int j = 0; j < n; j++) part[j] = (short)(audio[i + j] * 32767);
            capture.Push(part);
        }

        var lockedOk = await Task.WhenAny(locked.Task, Task.Delay(TimeSpan.FromSeconds(5)));
        Assert.True(lockedOk == locked.Task, "the receiver should lock onto the signal");
        var msgOk = await Task.WhenAny(sawMsg.Task, Task.Delay(TimeSpan.FromSeconds(5)));
        Assert.True(msgOk == sawMsg.Task, $"the message should be copied; got [{text}]");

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

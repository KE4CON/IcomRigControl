using IcomRigControl.Services;
using Xunit;

namespace IcomRigControl.Tests;

/// <summary>
/// The radio's network audio as an audio input: the resampler, the source, the capture
/// that features start, the routing between it and the computer's own inputs, and which
/// input a radio-listening feature picks.
/// </summary>
public class NetworkRadioAudioTests
{
    private static short[] Tone(double hz, int rate, int count, double amplitude = 10000, int offset = 0)
    {
        var s = new short[count];
        for (int i = 0; i < count; i++)
            s[i] = (short)Math.Round(amplitude * Math.Sin(2 * Math.PI * hz * (i + offset) / rate));
        return s;
    }

    private static double Rms(ReadOnlySpan<short> s)
    {
        double sum = 0;
        foreach (short v in s) sum += (double)v * v;
        return Math.Sqrt(sum / s.Length);
    }

    /// Strength of one frequency in a block (single-bin DFT), as an amplitude.
    private static double Level(short[] s, double hz, int rate)
    {
        double re = 0, im = 0;
        for (int i = 0; i < s.Length; i++)
        {
            double a = 2 * Math.PI * hz * i / rate;
            re += s[i] * Math.Cos(a);
            im -= s[i] * Math.Sin(a);
        }
        return 2 * Math.Sqrt(re * re + im * im) / s.Length;
    }

    [Fact]
    public void Resampler_48kTo8k_KeepsAVoiceToneAtItsFrequencyAndLevel()
    {
        var r = new StreamingResampler(48000, 8000);
        var outp = r.Process(Tone(1000, 48000, 48000));
        Assert.InRange(outp.Length, 7999, 8001);

        var settled = outp[100..];                       // skip the filter's start-up
        Assert.InRange(Level(settled, 1000, 8000), 9500, 10500);
        Assert.True(Level(settled, 1100, 8000) < 300);   // no energy moved elsewhere
    }

    [Fact]
    public void Resampler_48kTo8k_RemovesSoundsAboveTheNewLimit_InsteadOfFoldingThemIn()
    {
        // 7 kHz is above 8 kHz audio's 4 kHz limit. Without the filter it would
        // reappear as a false 1 kHz tone (8 - 7).
        var r = new StreamingResampler(48000, 8000);
        var outp = r.Process(Tone(7000, 48000, 48000))[100..];
        Assert.True(Level(outp, 1000, 8000) < 100, $"alias level {Level(outp, 1000, 8000):F0}");
        Assert.True(Rms(outp) < 100);
    }

    [Fact]
    public void Resampler_BlockByBlock_MatchesOneLongBlock()
    {
        var input = Tone(700, 48000, 9600);
        var whole = new StreamingResampler(48000, 11025).Process(input);

        var split = new StreamingResampler(48000, 11025);
        var parts = new List<short>();
        int pos = 0;
        foreach (int size in new[] { 480, 1, 999, 2000, 3000, 3120 })
        {
            parts.AddRange(split.Process(input.AsSpan(pos, size)));
            pos += size;
        }
        Assert.Equal(9600, pos);
        Assert.Equal(whole, parts.ToArray());
    }

    [Fact]
    public void Resampler_UpAndSameRate()
    {
        Assert.Equal(new short[] { 1, 2, 3 }, new StreamingResampler(48000, 48000).Process(new short[] { 1, 2, 3 }));
        var up = new StreamingResampler(8000, 48000).Process(Tone(500, 8000, 8000));
        Assert.InRange(up.Length, 47990, 48010);
        Assert.InRange(Level(up[600..], 500, 48000), 9000, 10500);
    }

    [Fact]
    public void Resampler_LowPassTaps_SumToOne()
    {
        Assert.Equal(1.0, StreamingResampler.DesignLowPass(0.075, 63).Sum(), 9);
    }

    [Fact]
    public void Capture_GetsTheRadiosAudio_AtTheRateItAskedFor_AndStopsCleanly()
    {
        var source = new NetworkRadioAudio();
        var capture = new NetworkAudioCapture(source);
        int samples = 0;
        capture.SamplesCaptured += (_, s) => samples += s.Length;

        capture.Start(12000);
        Assert.True(capture.IsCapturing);
        for (int i = 0; i < 100; i++) source.Publish(Tone(1000, 48000, 480, offset: i * 480), 48000); // 1 s
        Assert.InRange(samples, 11990, 12000);
        Assert.NotNull(source.LastAudioUtc);

        capture.Stop();
        Assert.False(capture.IsCapturing);
        Assert.Equal(0, source.ListenerCount);
        source.Publish(new short[480], 48000);
        Assert.InRange(samples, 11990, 12000);
    }

    [Fact]
    public void Source_AFailingListener_IsRecorded_AndDoesNotStopTheOthers()
    {
        var source = new NetworkRadioAudio();
        var bad = new NetworkAudioCapture(source);
        var good = new NetworkAudioCapture(source);
        bad.SamplesCaptured += (_, _) => throw new InvalidOperationException("decoder broke");
        int got = 0;
        good.SamplesCaptured += (_, s) => got += s.Length;
        bad.Start(48000);
        good.Start(48000);

        source.Publish(new short[] { 1, 2, 3 }, 48000);

        Assert.Equal(3, got);
        Assert.Equal("decoder broke", source.LastError);
    }

    private sealed class FakeLocalCapture : IAudioCapture
    {
        public bool IsCapturing { get; private set; }
        public string? StartedWith { get; private set; } = "(not started)";
        public event EventHandler<short[]>? SamplesCaptured;
        public void Start(int sampleRateHz, string? deviceName = null) { IsCapturing = true; StartedWith = deviceName; }
        public void Stop() => IsCapturing = false;
        public List<string> GetAvailableDevices() => new() { "USB Audio CODEC", "Built-in Microphone" };
        public void Raise(short[] s) => SamplesCaptured?.Invoke(this, s);
    }

    [Fact]
    public void Routed_ListsTheRadio_OnlyInNetworkMode()
    {
        var source = new NetworkRadioAudio();
        var routed = new RoutedAudioCapture(new FakeLocalCapture(), new NetworkAudioCapture(source), source);
        Assert.Equal(new[] { "USB Audio CODEC", "Built-in Microphone" }, routed.GetAvailableDevices());

        source.IsOffered = true;
        Assert.Equal(new[] { NetworkRadioAudio.DeviceName, "USB Audio CODEC", "Built-in Microphone" },
            routed.GetAvailableDevices());
    }

    [Fact]
    public void Routed_StartsTheNetworkAudio_OrTheComputersInput_ByName()
    {
        var source = new NetworkRadioAudio { IsOffered = true };
        var local = new FakeLocalCapture();
        var routed = new RoutedAudioCapture(local, new NetworkAudioCapture(source), source);
        var got = new List<short>();
        routed.SamplesCaptured += (_, s) => got.AddRange(s);

        routed.Start(48000, NetworkRadioAudio.DeviceName);
        Assert.False(local.IsCapturing);
        Assert.Equal(1, source.ListenerCount);
        source.Publish(new short[] { 5, 6 }, 48000);
        Assert.Equal(new short[] { 5, 6 }, got);
        routed.Stop();
        Assert.Equal(0, source.ListenerCount);

        routed.Start(48000, "USB Audio CODEC");
        Assert.Equal("USB Audio CODEC", local.StartedWith);
        local.Raise(new short[] { 9 });
        Assert.Equal(new short[] { 5, 6, 9 }, got);
        routed.Stop();
        Assert.False(local.IsCapturing);
    }

    [Theory]
    [InlineData("Network", "", NetworkRadioAudio.DeviceName)]            // nothing chosen: the radio's network audio
    [InlineData("Network", "USB Audio CODEC", "USB Audio CODEC")]        // an explicit choice wins
    [InlineData("Serial", "", null)]                                      // USB: the default input, as before
    [InlineData("Serial", "USB Audio CODEC", "USB Audio CODEC")]
    [InlineData("Serial", NetworkRadioAudio.DeviceName, null)]           // no network audio outside Network mode
    [InlineData("Network", NetworkRadioAudio.DeviceName, NetworkRadioAudio.DeviceName)]
    public void RadioAudioDevice_PicksTheRightInput(string mode, string chosen, string? expected)
    {
        var settings = new AppSettings { ConnectionMode = mode };
        Assert.Equal(expected, AudioDevices.RadioAudioDevice(settings, chosen));
    }
}

/// <summary>
/// Transmit audio over the network connection: the player that clips go through, the
/// live stream output, and the routing between them and the computer's own outputs.
/// The connection itself is faked by a <see cref="NetworkTransmitEndpoint"/>.
/// </summary>
public class NetworkTransmitAudioTests
{
    private sealed class FakeLink
    {
        public readonly List<short> Sent = new();
        public int Clears;
        public TaskCompletionSource Drained = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public bool AutoDrain = true;

        public NetworkTransmitEndpoint Endpoint(int radioBufferMs = 0) => new(
            48000, radioBufferMs,
            Enqueue: s => { lock (Sent) Sent.AddRange(s); },
            Clear: () => { Clears++; Drained.TrySetResult(); },
            QueuedSamples: () => AutoDrain ? 0 : Sent.Count,
            WaitSentAsync: ct => AutoDrain ? Task.CompletedTask : Drained.Task.WaitAsync(ct));
    }

    [Fact]
    public async Task Player_SendsTheClip_ConvertedTo48kHz16Bit()
    {
        var link = new FakeLink();
        var source = new NetworkRadioAudio { Transmitter = link.Endpoint() };
        var player = new NetworkAudioPlayer(source);

        var clip = new float[12000]; // 1 s at 12 kHz
        for (int i = 0; i < clip.Length; i++) clip[i] = (float)(0.5 * Math.Sin(2 * Math.PI * 1000 * i / 12000.0));
        clip[0] = 2f; // over full scale: clipped, not wrapped
        await player.PlayAsync(clip, 12000);

        Assert.InRange(link.Sent.Count, 47990, 48010);
        Assert.True(link.Sent.Max() <= short.MaxValue && link.Sent.Skip(200).Max() is > 15000 and < 17000);
        Assert.False(player.IsPlaying);
    }

    [Fact]
    public async Task Player_WaitsUntilSentAndTheRadioHasPlayedIt()
    {
        var link = new FakeLink { AutoDrain = false };
        var source = new NetworkRadioAudio { Transmitter = link.Endpoint(radioBufferMs: 150) };
        var player = new NetworkAudioPlayer(source);

        var play = player.PlayAsync(new float[4800], 48000);
        await Task.Delay(100);
        Assert.False(play.IsCompleted);          // still sending: the caller must not un-key yet
        Assert.True(player.IsPlaying);

        var drainedAt = DateTime.UtcNow;
        link.Drained.SetResult();
        await play.WaitAsync(TimeSpan.FromSeconds(5));
        Assert.True(DateTime.UtcNow - drainedAt >= TimeSpan.FromMilliseconds(130)); // + the radio's buffer
    }

    [Fact]
    public async Task Player_Stop_DropsTheRestAndReturns()
    {
        var link = new FakeLink { AutoDrain = false };
        var source = new NetworkRadioAudio { Transmitter = link.Endpoint(radioBufferMs: 150) };
        var player = new NetworkAudioPlayer(source);

        var play = player.PlayAsync(new float[48000 * 10], 48000);
        await Task.Delay(50);
        player.Stop();
        await play.WaitAsync(TimeSpan.FromSeconds(2));
        Assert.True(link.Clears >= 1);
        Assert.False(player.IsPlaying);
    }

    [Fact]
    public async Task Player_NotConnected_SaysSo()
    {
        var player = new NetworkAudioPlayer(new NetworkRadioAudio());
        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() => player.PlayAsync(new float[10], 48000));
        Assert.Contains("not connected over the network", ex.Message);
    }

    [Fact]
    public void StreamOutput_Resamples_AndDropsRatherThanFallFarBehind()
    {
        var link = new FakeLink { AutoDrain = false };
        var source = new NetworkRadioAudio { Transmitter = link.Endpoint() };
        var output = new NetworkAudioStreamOutput(source);

        output.Start(8000);
        output.Write(new short[800]);            // 100 ms at 8 kHz
        Assert.InRange(link.Sent.Count, 4790, 4810);

        for (int i = 0; i < 40; i++) output.Write(new short[800]); // 4 s more, nothing drained
        Assert.True(output.DroppedFrames > 0);
        Assert.InRange(link.Sent.Count, 96000, 96000 + 4810);   // capped near 2 s of backlog

        output.Stop();
        Assert.Equal(1, link.Clears);
    }

    private sealed class FakeLocalPlayer : IAudioPlayer
    {
        public string? PlayedOn = "(not played)";
        public bool IsPlaying => false;
        public Task PlayAsync(float[] samples, int sampleRateHz, string? deviceName = null) { PlayedOn = deviceName; return Task.CompletedTask; }
        public void Stop() { }
        public List<string> GetAvailableDevices() => new() { "USB Audio CODEC" };
    }

    [Fact]
    public async Task RoutedPlayer_SendsToTheRadioOverTheNetwork_OnlyByName()
    {
        var link = new FakeLink();
        var source = new NetworkRadioAudio { Transmitter = link.Endpoint() };
        var local = new FakeLocalPlayer();
        var routed = new RoutedAudioPlayer(local, new NetworkAudioPlayer(source), source);

        Assert.Equal(new[] { "USB Audio CODEC" }, routed.GetAvailableDevices());
        source.IsOffered = true;
        Assert.Equal(new[] { NetworkRadioAudio.DeviceName, "USB Audio CODEC" }, routed.GetAvailableDevices());

        await routed.PlayAsync(new float[480], 48000, NetworkRadioAudio.DeviceName);
        Assert.Equal(480, link.Sent.Count);
        Assert.Equal("(not played)", local.PlayedOn);

        await routed.PlayAsync(new float[480], 48000, "USB Audio CODEC");
        Assert.Equal("USB Audio CODEC", local.PlayedOn);
        Assert.Equal(480, link.Sent.Count);
    }

    private sealed class FakeLocalStream : IAudioStreamOutput
    {
        public string? StartedOn = "(not started)";
        public int Frames;
        public void Start(int sampleRateHz, string? deviceName = null) => StartedOn = deviceName;
        public void Write(short[] pcmFrame) => Frames++;
        public void Stop() { }
    }

    [Fact]
    public void RoutedStream_PicksByName()
    {
        var link = new FakeLink();
        var source = new NetworkRadioAudio { Transmitter = link.Endpoint() };
        var local = new FakeLocalStream();
        var routed = new RoutedAudioStreamOutput(local, new NetworkAudioStreamOutput(source));

        routed.Start(48000, NetworkRadioAudio.DeviceName);
        routed.Write(new short[960]);
        routed.Stop();
        Assert.Equal(960, link.Sent.Count);
        Assert.Equal(0, local.Frames);

        routed.Start(48000, "Speakers");
        routed.Write(new short[960]);
        Assert.Equal("Speakers", local.StartedOn);
        Assert.Equal(1, local.Frames);
    }
}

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

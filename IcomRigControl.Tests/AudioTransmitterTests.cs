using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using IcomRigControl.RigModel;
using IcomRigControl.Services;
using Xunit;

namespace IcomRigControl.Tests;

public class AudioTransmitterTests
{
    [Fact]
    public async Task Transmit_KeysPtt_Plays_ThenUnkeys()
    {
        var rig = new Transceiver(new FakeCivTransport(), RadioModel.IC7300);
        var player = new RecordingPlayer { Rig = rig };
        var tx = new AudioTransmitter(rig, player);

        bool sent = await tx.TransmitAsync(new float[4410], 44100, null, pttSettleMilliseconds: 0);

        Assert.True(sent);
        Assert.True(player.Played, "audio should have been played");
        Assert.True(player.WasKeyedWhilePlaying, "PTT must be keyed during playback");
        Assert.False(rig.PttActive, "PTT must be released after transmit");
    }

    [Fact]
    public async Task Transmit_DoesNotKey_WhenInhibited()
    {
        var rig = new Transceiver(new FakeCivTransport(), RadioModel.IC7300) { TransmitInhibited = true };
        var player = new RecordingPlayer { Rig = rig };
        var tx = new AudioTransmitter(rig, player);

        await tx.TransmitAsync(new float[4410], 44100, null, pttSettleMilliseconds: 0);

        Assert.False(player.WasKeyedWhilePlaying, "TX-inhibit must prevent keying");
        Assert.False(rig.PttActive);
    }

    [Fact]
    public async Task Stop_BeforeTheAudioStarts_PlaysNothing_AndUnkeys()
    {
        var rig = new Transceiver(new FakeCivTransport(), RadioModel.IC7300);
        var player = new RecordingPlayer { Rig = rig };
        using var stop = new CancellationTokenSource();
        Task<bool> sending = new AudioTransmitter(rig, player).TransmitAsync(
            new float[4410], 44100, null, pttSettleMilliseconds: 200, stop: stop.Token);
        stop.Cancel();

        Assert.True(await sending);
        Assert.False(player.Played);
        Assert.False(rig.PttActive);
    }

    [Fact]
    public async Task Stop_WhileThePlayerIsStillOpening_KeepsAskingUntilItEnds()
    {
        var rig = new Transceiver(new FakeCivTransport(), RadioModel.IC7300);
        var player = new SlowToStopPlayer();
        using var stop = new CancellationTokenSource();
        Task<bool> sending = new AudioTransmitter(rig, player).TransmitAsync(
            new float[4410], 44100, null, pttSettleMilliseconds: 0, stop: stop.Token);
        stop.Cancel();

        Assert.True(await sending.WaitAsync(System.TimeSpan.FromSeconds(30)));
        Assert.False(rig.PttActive);
    }

    /// Ignores the first two stops, as a player does before its sound device is open.
    private sealed class SlowToStopPlayer : IAudioPlayer
    {
        private readonly TaskCompletionSource _ended = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private int _stops;
        public bool IsPlaying => !_ended.Task.IsCompleted;
        public Task PlayAsync(float[] samples, int sampleRateHz, string? deviceName = null) => _ended.Task;
        public void Stop() { if (++_stops == 3) _ended.TrySetResult(); }
        public List<string> GetAvailableDevices() => new();
    }

    [Fact]
    public async Task Gain_ScalesTheAudioBeforePlaying()
    {
        var rig = new Transceiver(new FakeCivTransport(), RadioModel.IC7300);
        var player = new RecordingPlayer { Rig = rig };
        var tx = new AudioTransmitter(rig, player) { Gain = 0.5 };

        var audio = new float[] { 1.0f, -1.0f, 0.4f };
        await tx.TransmitAsync(audio, 48000, null, pttSettleMilliseconds: 0);

        Assert.NotNull(player.LastSamples);
        Assert.Equal(0.5f, player.LastSamples![0], 5);
        Assert.Equal(-0.5f, player.LastSamples![1], 5);
        Assert.Equal(0.2f, player.LastSamples![2], 5);
    }

    [Fact]
    public async Task Gain_OfOne_PassesAudioThroughUnchanged()
    {
        var rig = new Transceiver(new FakeCivTransport(), RadioModel.IC7300);
        var player = new RecordingPlayer { Rig = rig };
        var tx = new AudioTransmitter(rig, player); // default Gain 1.0

        var audio = new float[] { 1.0f, -1.0f, 0.4f };
        await tx.TransmitAsync(audio, 48000, null, pttSettleMilliseconds: 0);

        Assert.Same(audio, player.LastSamples); // no copy, no scaling at unity gain
    }

    [Fact]
    public void Gain_IsClampedToZeroOne()
    {
        var rig = new Transceiver(new FakeCivTransport(), RadioModel.IC7300);
        var tx = new AudioTransmitter(rig, new RecordingPlayer());

        tx.Gain = 2.5;
        Assert.Equal(1.0, tx.Gain);
        tx.Gain = -0.3;
        Assert.Equal(0.0, tx.Gain);
    }

    private sealed class RecordingPlayer : IAudioPlayer
    {
        public bool Played { get; private set; }
        public bool WasKeyedWhilePlaying { get; private set; }
        public float[]? LastSamples { get; private set; }
        public Transceiver? Rig { get; set; } // observed so we can assert keying during playback
        public bool IsPlaying => false;

        public Task PlayAsync(float[] samples, int sampleRateHz, string? deviceName = null)
        {
            Played = true;
            LastSamples = samples;
            if (Rig is not null) WasKeyedWhilePlaying = Rig.PttActive;
            return Task.CompletedTask;
        }

        public void Stop() { }
        public List<string> GetAvailableDevices() => new();
    }
}

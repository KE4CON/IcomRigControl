using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using IcomRigControl.RigModel;
using IcomRigControl.Services;
using Xunit;

namespace IcomRigControl.Tests;

public class VoiceKeyerTests
{
    private sealed class RecordingPlayer : IAudioPlayer
    {
        public Transceiver? Rig { get; set; }
        public bool WasKeyedWhilePlaying { get; private set; }
        public float[]? LastSamples { get; private set; }
        public int LastRate { get; private set; }
        public bool IsPlaying => false;

        public Task PlayAsync(float[] samples, int sampleRateHz, string? deviceName = null)
        {
            LastSamples = samples;
            LastRate = sampleRateHz;
            if (Rig is not null) WasKeyedWhilePlaying = Rig.PttActive;
            return Task.CompletedTask;
        }
        public void Stop() { }
        public List<string> GetAvailableDevices() => new();
    }

    // The capture factory is only used by StartRecording, which these send-path tests
    // never call; a throwing factory proves Send never touches capture.
    private static IAudioCapture NoCapture() => throw new InvalidOperationException("capture not expected");

    private static string WriteWav(float[] samples, int rate)
    {
        string path = Path.Combine(Path.GetTempPath(), $"vktest_{Guid.NewGuid():N}.wav");
        WavAudio.WriteFloatMono(path, samples, rate);
        return path;
    }

    [Fact]
    public async Task Send_PlaysTheRecording_AndKeysThenUnkeys()
    {
        var rig = new Transceiver(new FakeCivTransport(), RadioModel.IC7300);
        var player = new RecordingPlayer { Rig = rig };
        var keyer = new VoiceKeyer(rig, player, NoCapture);

        var src = new float[] { 0.5f, -0.5f, 0.25f };
        string path = WriteWav(src, 44100);
        try
        {
            var result = await keyer.SendAsync(new VoiceKeyerMessage("CQ", path));

            Assert.Equal(VoiceKeyerResult.Sent, result);
            Assert.True(player.WasKeyedWhilePlaying, "PTT must be keyed while the recording plays");
            Assert.False(rig.PttActive, "PTT must be released after sending");
            Assert.NotNull(player.LastSamples);
            Assert.Equal(44100, player.LastRate);
            Assert.Equal(src.Length, player.LastSamples!.Length);
            Assert.Equal(src[0], player.LastSamples![0], 3);
        }
        finally { File.Delete(path); }
    }

    [Fact]
    public async Task Send_Refuses_WhenTransmitInhibited()
    {
        var rig = new Transceiver(new FakeCivTransport(), RadioModel.IC7300) { TransmitInhibited = true };
        var player = new RecordingPlayer { Rig = rig };
        var keyer = new VoiceKeyer(rig, player, NoCapture);

        string path = WriteWav(new float[] { 0.1f, 0.2f }, 44100);
        try
        {
            var result = await keyer.SendAsync(new VoiceKeyerMessage("CQ", path));

            Assert.Equal(VoiceKeyerResult.Inhibited, result);
            Assert.Null(player.LastSamples); // nothing was played
            Assert.False(rig.PttActive);
        }
        finally { File.Delete(path); }
    }

    [Fact]
    public async Task Send_ReportsNoRecording_WhenFileMissing()
    {
        var rig = new Transceiver(new FakeCivTransport(), RadioModel.IC7300);
        var player = new RecordingPlayer { Rig = rig };
        var keyer = new VoiceKeyer(rig, player, NoCapture);

        var result = await keyer.SendAsync(
            new VoiceKeyerMessage("CQ", Path.Combine(Path.GetTempPath(), "does_not_exist_vk.wav")));

        Assert.Equal(VoiceKeyerResult.NoRecording, result);
        Assert.Null(player.LastSamples);
    }

    [Fact]
    public async Task Send_AppliesDriveGain()
    {
        var rig = new Transceiver(new FakeCivTransport(), RadioModel.IC7300);
        var player = new RecordingPlayer { Rig = rig };
        var keyer = new VoiceKeyer(rig, player, NoCapture);

        string path = WriteWav(new float[] { 1.0f, -1.0f }, 44100);
        try
        {
            await keyer.SendAsync(new VoiceKeyerMessage("CQ", path), driveGain: 0.5);
            Assert.NotNull(player.LastSamples);
            Assert.Equal(0.5f, player.LastSamples![0], 2);
            Assert.Equal(-0.5f, player.LastSamples![1], 2);
        }
        finally { File.Delete(path); }
    }

    [Fact]
    public void Message_PersistsThroughAppSettingsJson()
    {
        var s = new AppSettings();
        s.VoiceKeyerMessages.Add(new VoiceKeyerMessage("CQ", @"C:\x\cq.wav"));
        var json = System.Text.Json.JsonSerializer.Serialize(s);
        var back = System.Text.Json.JsonSerializer.Deserialize<AppSettings>(json)!;
        Assert.Single(back.VoiceKeyerMessages);
        Assert.Equal("CQ", back.VoiceKeyerMessages[0].Name);
        Assert.Equal(@"C:\x\cq.wav", back.VoiceKeyerMessages[0].FilePath);
    }
}

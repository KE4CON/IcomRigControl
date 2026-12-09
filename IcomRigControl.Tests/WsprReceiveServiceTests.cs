using System;
using System.Collections.Generic;
using IcomRigControl.CivEngine;
using IcomRigControl.Services;
using Xunit;

namespace IcomRigControl.Tests;

/// <summary>
/// WsprReceiveService: the live even-minute collector's decode step. The wall-clock alignment can't
/// be unit-tested deterministically, so this drives the service's public DecodeWindow — the same
/// method the live path calls off-thread — with a known transmission and confirms the spot + event.
/// </summary>
public class WsprReceiveServiceTests
{
    [Fact]
    public void DecodeWindow_DecodesAKnownTransmission_AndRaisesTheSpot()
    {
        var profile = new WsprProfile(1500.0);
        float[] audio = WsprModulator.Transmit("K1ABC", "FN42", 37, profile, 12000);

        var service = new WsprReceiveService(new FakeCapture(), profile, sampleRateHz: 12000);
        WsprDecode? raised = null;
        service.SpotDecoded += (_, d) => raised = d;

        WsprDecode? returned = service.DecodeWindow(audio);

        Assert.NotNull(returned);
        Assert.Equal("K1ABC FN42 37", returned!.Message.ToString());
        Assert.NotNull(raised);
        Assert.Equal(returned.Message.ToString(), raised!.Message.ToString());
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

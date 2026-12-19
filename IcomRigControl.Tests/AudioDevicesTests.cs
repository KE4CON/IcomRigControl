using System;
using IcomRigControl.Services;
using Xunit;

namespace IcomRigControl.Tests;

public class AudioDevicesTests
{
    [Fact]
    public void CreatePlayer_ReturnsThePlatformPlayer()
    {
        var player = AudioDevices.CreatePlayer();
        Assert.NotNull(player);

        if (OperatingSystem.IsWindows()) Assert.IsType<NAudioPlayer>(player);
        else if (OperatingSystem.IsMacOS()) Assert.IsType<MacAudioPlayer>(player);
        else Assert.IsType<LinuxAudioPlayer>(player);
    }

    [Fact]
    public void CreateCapture_ReturnsThePlatformCapture_AndStartsIdle()
    {
        var capture = AudioDevices.CreateCapture();
        Assert.NotNull(capture);
        Assert.False(capture.IsCapturing);

        // The computer's input sits inside the router that also offers the radio's
        // network audio (Network mode); the platform choice must still be right.
        var local = Assert.IsType<RoutedAudioCapture>(capture).Local;
        if (OperatingSystem.IsWindows()) Assert.IsType<NAudioCapture>(local);
        else if (OperatingSystem.IsLinux()) Assert.IsType<LinuxAudioCapture>(local);
        else Assert.IsType<MacAudioCapture>(local);
    }
}

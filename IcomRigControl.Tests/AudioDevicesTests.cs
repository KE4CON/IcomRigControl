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

        // The computer's output sits inside the router that also offers the radio's
        // network transmit audio (Network mode); the platform choice must still be right.
        var local = Assert.IsType<RoutedAudioPlayer>(player).Local;
        if (OperatingSystem.IsWindows()) Assert.IsType<NAudioPlayer>(local);
        else if (OperatingSystem.IsMacOS()) Assert.IsType<MacAudioPlayer>(local);
        else Assert.IsType<LinuxAudioPlayer>(local);
    }

    [Fact]
    public void CreateStreamOutput_ReturnsThePlatformStreamOutput()
    {
        var output = AudioDevices.CreateStreamOutput();
        var local = Assert.IsType<RoutedAudioStreamOutput>(output).Local;
        if (OperatingSystem.IsWindows()) Assert.IsType<NAudioStreamOutput>(local);
        else if (OperatingSystem.IsLinux()) Assert.IsType<LinuxStreamOutput>(local);
        else Assert.IsType<MacStreamOutput>(local);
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

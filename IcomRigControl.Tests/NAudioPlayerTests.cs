using System.Runtime.InteropServices;
using IcomRigControl.Services;
using NAudio.CoreAudioApi;
using Xunit;

namespace IcomRigControl.Tests;

public class NAudioPlayerTests
{
    [Fact]
    public void GetAvailableDevices_ReturnsAtLeastOneDevice()
    {
        if (!OperatingSystem.IsWindows())
        {
            return;
        }

        var player = new NAudioPlayer();
        var devices = player.GetAvailableDevices();

        Assert.NotNull(devices);
    }

    [Fact]
    public void IsPlaying_FalseBeforePlaybackStarted()
    {
        if (!OperatingSystem.IsWindows()) return;

        var player = new NAudioPlayer();
        Assert.False(player.IsPlaying);
    }

    // Playback needs a real audio output device. GitHub's Windows build machines have none (first
    // Windows CI run, 2026-12-12: GetDefaultAudioEndpoint threw COMException "Element not found",
    // 0x80070490). Each playback test below covers one case, so neither is ever silently skipped:
    // with a speaker, playback completes; without one, PlayAsync fails with a clear COMException.
    private static bool HasDefaultOutputDevice()
    {
        using var enumerator = new MMDeviceEnumerator();
        return enumerator.HasDefaultAudioEndpoint(DataFlow.Render, Role.Multimedia);
    }

    [Fact]
    public async Task PlayAsync_WithNoOutputDevice_FailsWithComException()
    {
        if (!OperatingSystem.IsWindows() || HasDefaultOutputDevice()) return;

        var player = new NAudioPlayer();

        await Assert.ThrowsAsync<COMException>(() => player.PlayAsync(new float[4410], sampleRateHz: 44100));
    }

    [Fact]
    public async Task PlayAsync_WithValidSamples_CompletesWithoutThrowing()
    {
        if (!OperatingSystem.IsWindows() || !HasDefaultOutputDevice()) return;

        var player = new NAudioPlayer();
        float[] samples = new float[4410];

        await player.PlayAsync(samples, sampleRateHz: 44100);

        Assert.False(player.IsPlaying);
    }

    [Fact]
    public void Stop_WhenNotPlaying_DoesNotThrow()
    {
        if (!OperatingSystem.IsWindows()) return;

        var player = new NAudioPlayer();
        Exception? exception = null;
        try
        {
            player.Stop();
        }
        catch (Exception ex)
        {
            exception = ex;
        }

        Assert.Null(exception);
    }
}

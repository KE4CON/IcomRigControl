using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using IcomRigControl.RigModel;
using IcomRigControl.Services;
using Xunit;

namespace IcomRigControl.Tests;

public class AutoDriveCalibratorTests
{
    // A synthetic radio: ALC is 0 until drive gain crosses a threshold, then rises linearly.
    // This is the monotonic drive->ALC relationship the search assumes. We record every gain the
    // search probed so we can assert it keys the radio a bounded number of times.
    private static Func<double, Task<double>> AlcCurve(double threshold, double slope, List<double>? probed = null)
        => gain =>
        {
            probed?.Add(gain);
            double alc = gain <= threshold ? 0.0 : (gain - threshold) * slope;
            return Task.FromResult(alc);
        };

    [Fact]
    public async Task Search_FindsGainAtTheAlcThreshold()
    {
        // ALC starts at gain 0.4; slope steep. Target 0.05 ± 0.03 => safe ALC <= 0.08.
        // The largest safe gain is ~0.4 + 0.08/slope.
        const double threshold = 0.4, slope = 2.0;
        var result = await AutoDriveCalibrator.SearchAsync(
            AlcCurve(threshold, slope), targetAlc: 0.05, tolerance: 0.03, maxIterations: 20);

        Assert.Equal(AutoDriveCalibrator.CalibrationStatus.Converged, result.Status);
        Assert.True(result.MeasuredAlc <= 0.08 + 1e-9, $"ALC {result.MeasuredAlc} should not exceed target+tolerance");
        // Converged gain should be just above the threshold, not far below it (we want max clean drive).
        Assert.True(result.Gain > threshold, $"gain {result.Gain} should be above the ALC threshold {threshold}");
        Assert.True(result.Gain < threshold + 0.1, $"gain {result.Gain} should be near the threshold, using available drive");
    }

    [Fact]
    public async Task Search_ReturnsFullGain_WhenAlcAlreadyCleanAtFullDrive()
    {
        // A quiet audio path: ALC never leaves 0 even at full drive. No reduction wanted.
        var result = await AutoDriveCalibrator.SearchAsync(
            _ => Task.FromResult(0.0), targetAlc: 0.05, tolerance: 0.03);

        Assert.Equal(AutoDriveCalibrator.CalibrationStatus.Converged, result.Status);
        Assert.Equal(1.0, result.Gain);
        Assert.Equal(1, result.Iterations); // one probe at full drive, found clean, done
    }

    [Fact]
    public async Task Search_ReportsFloorReached_WhenEvenMinGainIsTooHot()
    {
        // ALC is hot across the whole range (threshold below minGain): even minimum drive overdrives.
        var result = await AutoDriveCalibrator.SearchAsync(
            AlcCurve(threshold: 0.0, slope: 5.0), targetAlc: 0.05, tolerance: 0.03, minGain: 0.03);

        Assert.Equal(AutoDriveCalibrator.CalibrationStatus.FloorReached, result.Status);
        Assert.Equal(0.03, result.Gain);
        Assert.True(result.MeasuredAlc > 0.08, "floor ALC should still be above target+tolerance");
    }

    [Fact]
    public async Task Search_ReportsInhibited_WhenProbeCannotTransmit()
    {
        var result = await AutoDriveCalibrator.SearchAsync(
            _ => Task.FromResult(-1.0), targetAlc: 0.05, tolerance: 0.03);

        Assert.Equal(AutoDriveCalibrator.CalibrationStatus.Inhibited, result.Status);
    }

    [Fact]
    public async Task Search_KeysTheRadioABoundedNumberOfTimes()
    {
        var probed = new List<double>();
        var result = await AutoDriveCalibrator.SearchAsync(
            AlcCurve(0.4, 2.0, probed), targetAlc: 0.05, tolerance: 0.03, maxIterations: 8);

        Assert.True(probed.Count <= 8, $"search keyed the radio {probed.Count} times, cap is 8");
        Assert.Equal(probed.Count, result.Iterations);
    }

    [Fact]
    public async Task Search_HonorsCancellation()
    {
        using var cts = new CancellationTokenSource();
        var result = await AutoDriveCalibrator.SearchAsync(
            gain => { cts.Cancel(); return Task.FromResult(0.5); }, // hot -> would keep searching
            targetAlc: 0.05, tolerance: 0.03, ct: cts.Token);

        Assert.Equal(AutoDriveCalibrator.CalibrationStatus.Aborted, result.Status);
    }

    [Fact]
    public void GenerateTone_HasRequestedLengthAndAmplitude()
    {
        float[] tone = AutoDriveCalibrator.GenerateTone(freqHz: 1500, seconds: 0.5, sampleRateHz: 48000, amplitude: 0.8);

        Assert.Equal(24000, tone.Length); // 0.5s * 48000
        float max = 0;
        foreach (var s in tone) max = Math.Max(max, Math.Abs(s));
        Assert.True(max > 0.75 && max <= 0.8001, $"peak {max} should reach ~0.8 amplitude");
    }

    [Fact]
    public async Task ToneProbe_ReturnsMinusOne_WhenTransmitInhibited()
    {
        var rig = new Transceiver(new FakeCivTransport(), RadioModel.IC7300) { TransmitInhibited = true };
        var tx = new AudioTransmitter(rig, new NullPlayer());
        var probe = AutoDriveCalibrator.CreateToneAlcProbe(rig, tx, sampleRateHz: 48000, toneSeconds: 0.05);

        double alc = await probe(1.0);

        Assert.Equal(-1.0, alc);
    }

    private sealed class NullPlayer : IAudioPlayer
    {
        public bool IsPlaying => false;
        public Task PlayAsync(float[] samples, int sampleRateHz, string? deviceName = null) => Task.CompletedTask;
        public void Stop() { }
        public List<string> GetAvailableDevices() => new();
    }
}

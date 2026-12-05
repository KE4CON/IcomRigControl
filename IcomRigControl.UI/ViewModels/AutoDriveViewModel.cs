using System;
using System.Threading;
using System.Threading.Tasks;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using IcomRigControl.RigModel;
using IcomRigControl.Services;

namespace IcomRigControl.UI.ViewModels;

/// <summary>
/// Auto-drive / ALC calibration window. Runs the <see cref="AutoDriveCalibrator"/> closed loop:
/// keys the radio with a steady test tone, reads the ALC meter, and lowers the TX-audio DRIVE
/// until ALC sits at the clean digital target — then saves that drive gain so every in-app
/// digital mode (RTTY/PSK/MT63/Feld-Hell) uses it.
///
/// This KEYS the transmitter, so the window warns the operator and is best run into a dummy load.
/// ALC itself is a read-only meter (15 13); this tunes drive, it does not "set the ALC".
/// Non-modal, drives the same shared Transceiver as the main window (TransmitInhibited + the SWR
/// guard still gate every keying).
/// </summary>
public partial class AutoDriveViewModel : ViewModelBase
{
    // Calibration targets. The loop only needs "near zero vs. moving", so these are deliberately
    // conservative; confirm/tune against real hardware in the live session (see CLAUDE.md).
    private const double TargetAlc = 0.05;
    private const double Tolerance = 0.03;

    private readonly SettingsService _settingsService;
    private readonly Transceiver _transceiver;
    private readonly AudioTransmitter _transmitter;
    private CancellationTokenSource? _cts;

    [ObservableProperty] private bool _isRunning;
    [ObservableProperty] private string _status;
    [ObservableProperty] private string _resultText = "";
    [ObservableProperty] private int _driveGainPercent;

    public AutoDriveViewModel(SettingsService settingsService, Transceiver transceiver, IAudioPlayer audioPlayer)
    {
        _settingsService = settingsService;
        _transceiver = transceiver;
        _transmitter = new AudioTransmitter(transceiver, audioPlayer);
        _driveGainPercent = (int)Math.Round(settingsService.Load().TxDriveGain * 100);
        _status = "Set the radio to a digital mode and connect it to a DUMMY LOAD. " +
                  "Start keys your transmitter with a test tone and lowers the drive until ALC reads clean.";
    }

    [RelayCommand]
    private async Task Start()
    {
        if (IsRunning) return;
        if (_transceiver.TransmitInhibited)
        {
            Status = "TX is inhibited — clear the TX-inhibit (red banner) before calibrating.";
            return;
        }

        IsRunning = true;
        ResultText = "";
        _cts = new CancellationTokenSource();
        try
        {
            var settings = _settingsService.Load();
            string? device = string.IsNullOrWhiteSpace(settings.AudioOutputDeviceName) ? null : settings.AudioOutputDeviceName;

            var baseProbe = AutoDriveCalibrator.CreateToneAlcProbe(
                _transceiver, _transmitter, sampleRateHz: 48000, toneHz: 1500, toneSeconds: 1.2, audioDeviceName: device);

            // Report each probe to the UI as it keys the radio.
            Func<double, Task<double>> probe = async gain =>
            {
                Dispatcher.UIThread.Post(() => Status = $"Transmitting test tone at {gain * 100:0}% drive…");
                double alc = await baseProbe(gain);
                Dispatcher.UIThread.Post(() =>
                    Status = alc < 0 ? "Could not key the radio." : $"At {gain * 100:0}% drive the ALC read {alc * 100:0}%.");
                return alc;
            };

            // Run off the UI thread so the window stays responsive while the tone plays.
            var result = await Task.Run(() => AutoDriveCalibrator.SearchAsync(
                probe, TargetAlc, Tolerance, maxIterations: 8, minGain: 0.03, _cts.Token));

            switch (result.Status)
            {
                case AutoDriveCalibrator.CalibrationStatus.Converged:
                    Persist(result.Gain);
                    ResultText = $"Done — drive set to {result.Gain * 100:0}% (ALC ~{result.MeasuredAlc * 100:0}%). " +
                                 "Saved; all in-app digital modes will use this drive level.";
                    Status = "Calibration complete.";
                    break;

                case AutoDriveCalibrator.CalibrationStatus.FloorReached:
                    Persist(result.Gain);
                    ResultText = $"Even {result.Gain * 100:0}% drive still over-drives (ALC ~{result.MeasuredAlc * 100:0}%). " +
                                 "Saved the lowest drive for now, but lower the radio's USB MOD / mic input level and run this again.";
                    Status = "Calibration finished with a warning.";
                    break;

                case AutoDriveCalibrator.CalibrationStatus.Inhibited:
                    ResultText = "Couldn't key the radio (TX is inhibited). Nothing changed.";
                    Status = "Calibration stopped.";
                    break;

                default: // Aborted
                    ResultText = "Calibration canceled. Nothing changed.";
                    Status = "Canceled.";
                    break;
            }
        }
        catch (OperationCanceledException)
        {
            ResultText = "Calibration canceled. Nothing changed.";
            Status = "Canceled.";
        }
        catch (Exception ex)
        {
            ResultText = $"Calibration error: {ex.Message}";
            Status = "Error.";
        }
        finally
        {
            IsRunning = false;
            _cts?.Dispose();
            _cts = null;
        }
    }

    [RelayCommand]
    private void Cancel() => _cts?.Cancel();

    /// Reset the drive back to full (undo a calibration).
    [RelayCommand]
    private void ResetDrive()
    {
        Persist(1.0);
        ResultText = "Drive reset to 100% (no reduction).";
        Status = "Drive reset.";
    }

    // Load-then-modify so we never clobber settings owned by other windows (standing rule).
    private void Persist(double gain)
    {
        var s = _settingsService.Load();
        s.TxDriveGain = gain;
        _settingsService.Save(s);
        DriveGainPercent = (int)Math.Round(gain * 100);
    }
}

using System;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using IcomRigControl.CivEngine;
using IcomRigControl.RigModel;
using IcomRigControl.Services;

namespace IcomRigControl.UI.ViewModels;

/// <summary>
/// WSPR beacon transmit window. WSPR sends a fixed, redundant message — callsign + 4-character
/// Maidenhead grid + transmit power (dBm) — as a ≈110.6 s 4-FSK signal, so weak-signal monitors
/// worldwide can report who they hear and map propagation. This ships the transmit side: build
/// the message, (optionally) wait for the next even UTC minute as the protocol requires, then key
/// the radio and play the tones through <see cref="AudioTransmitter"/> (so TX-inhibit and the SWR
/// guard still gate keying). Receiving/decoding WSPR off the air is a later phase. See CLAUDE.md.
/// </summary>
public partial class WsprTransmitViewModel : ViewModelBase, IDisposable
{
    private readonly SettingsService _settingsService;
    private readonly Transceiver _transceiver;
    private readonly IAudioPlayer _audioPlayer;
    private readonly AudioTransmitter _transmitter;
    private CancellationTokenSource? _cts;

    [ObservableProperty] private string _callsign = "";
    [ObservableProperty] private string _grid = "";
    [ObservableProperty] private int _powerDbm = 37;
    [ObservableProperty] private double _baseToneHz = 1500;
    [ObservableProperty] private bool _alignToEvenMinute = true;
    [ObservableProperty] private bool _isBusy;
    [ObservableProperty] private string _messagePreview = "";
    [ObservableProperty] private string _status =
        "Set the radio to USB on the band's WSPR dial frequency (e.g. 14.0956 MHz on 20 m). Fill in your callsign, 4-character grid and power, then Transmit. A WSPR beacon takes about 1 minute 51 seconds and starts on an even UTC minute.";

    /// Common WSPR power levels in dBm, with the watt equivalent for the picker.
    public string[] PowerChoices { get; } =
    {
        "0 dBm (1 mW)", "3 dBm (2 mW)", "7 dBm (5 mW)", "10 dBm (10 mW)", "13 dBm (20 mW)",
        "17 dBm (50 mW)", "20 dBm (100 mW)", "23 dBm (200 mW)", "27 dBm (500 mW)",
        "30 dBm (1 W)", "33 dBm (2 W)", "37 dBm (5 W)", "40 dBm (10 W)", "43 dBm (20 W)",
        "47 dBm (50 W)", "50 dBm (100 W)",
    };

    private static readonly int[] PowerValues =
        { 0, 3, 7, 10, 13, 17, 20, 23, 27, 30, 33, 37, 40, 43, 47, 50 };

    /// Bridges the power ComboBox (an index) to the dBm value the encoder wants.
    public int PowerChoiceIndex
    {
        get { int i = Array.IndexOf(PowerValues, PowerDbm); return i < 0 ? 11 : i; }
        set { if (value >= 0 && value < PowerValues.Length) PowerDbm = PowerValues[value]; }
    }

    public WsprTransmitViewModel(SettingsService settingsService, Transceiver transceiver, IAudioPlayer audioPlayer)
    {
        _settingsService = settingsService;
        _transceiver = transceiver;
        _audioPlayer = audioPlayer;
        _transmitter = new AudioTransmitter(transceiver, audioPlayer);

        var settings = settingsService.Load();
        _callsign = !string.IsNullOrWhiteSpace(settings.WsprCallsign) ? settings.WsprCallsign
            : settings.MyCallsign;
        _grid = !string.IsNullOrWhiteSpace(settings.WsprGrid) ? settings.WsprGrid
            : (settings.MyGrid.Length >= 4 ? settings.MyGrid[..4] : settings.MyGrid);
        _powerDbm = settings.WsprPowerDbm;
        _baseToneHz = settings.WsprBaseToneHz;
        _alignToEvenMinute = settings.WsprAlignToEvenMinute;
        UpdatePreview();
    }

    partial void OnCallsignChanged(string value) => UpdatePreview();
    partial void OnGridChanged(string value) => UpdatePreview();
    partial void OnPowerDbmChanged(int value) => UpdatePreview();

    /// Live preview of the exact beacon message, or a plain error if the call/grid can't encode.
    private void UpdatePreview()
    {
        string call = (Callsign ?? "").Trim().ToUpperInvariant();
        string grid = (Grid ?? "").Trim().ToUpperInvariant();
        if (call.Length == 0 || grid.Length == 0) { MessagePreview = ""; return; }
        try
        {
            WsprEncoder.Encode(call, grid, PowerDbm); // validates
            MessagePreview = $"{call} {grid} {PowerDbm}";
        }
        catch (Exception ex)
        {
            MessagePreview = "⚠ " + ex.Message;
        }
    }

    [RelayCommand]
    private void OpenDriveCalibration()
    {
        var vm = new AutoDriveViewModel(_settingsService, _transceiver, _audioPlayer);
        new Views.AutoDriveWindow { DataContext = vm }.Show();
    }

    /// Persist the current fields, build the beacon audio, optionally wait for the next even UTC
    /// minute, then key the radio and play it. Honors TX-inhibit / the SWR guard via AudioTransmitter.
    [RelayCommand]
    private async Task Transmit()
    {
        if (IsBusy) return;
        string call = (Callsign ?? "").Trim().ToUpperInvariant();
        string grid = (Grid ?? "").Trim().ToUpperInvariant();

        byte[] symbols;
        try
        {
            symbols = WsprEncoder.Encode(call, grid, PowerDbm);
        }
        catch (Exception ex)
        {
            Status = "Can't build the WSPR message: " + ex.Message;
            return;
        }

        var settings = _settingsService.Load();
        settings.WsprCallsign = call;
        settings.WsprGrid = grid;
        settings.WsprPowerDbm = PowerDbm;
        settings.WsprBaseToneHz = BaseToneHz;
        settings.WsprAlignToEvenMinute = AlignToEvenMinute;
        _settingsService.Save(settings);

        string? device = string.IsNullOrWhiteSpace(settings.AudioOutputDeviceName)
            ? null : settings.AudioOutputDeviceName;
        _transmitter.Gain = settings.TxDriveGain;

        const int sampleRate = 44100;
        float[] audio = WsprModulator.Modulate(symbols, new WsprProfile(BaseToneHz), sampleRate);

        _cts = new CancellationTokenSource();
        IsBusy = true;
        try
        {
            if (AlignToEvenMinute)
            {
                await WaitForEvenMinuteAsync(_cts.Token);
                if (_cts.IsCancellationRequested) { Status = "Cancelled."; return; }
            }

            Status = $"Transmitting {call} {grid} {PowerDbm} dBm (about 1 min 51 s)…";
            bool sent = await _transmitter.TransmitAsync(audio, sampleRate, device);
            Status = sent ? "Beacon sent." : "Busy transmitting — try again in a moment.";
        }
        catch (OperationCanceledException)
        {
            Status = "Cancelled.";
        }
        catch (Exception ex)
        {
            Status = "Transmit error: " + ex.Message;
        }
        finally
        {
            IsBusy = false;
            _cts?.Dispose();
            _cts = null;
        }
    }

    [RelayCommand]
    private void Cancel() => _cts?.Cancel();

    /// Wait until 1 second past the next even UTC minute (the WSPR start window), updating the
    /// countdown in Status. WSPR receivers align to the same boundary, so off-window TX won't decode.
    private async Task WaitForEvenMinuteAsync(CancellationToken token)
    {
        while (!token.IsCancellationRequested)
        {
            DateTime now = DateTime.UtcNow;
            // The next ":01 past an even UTC minute" strictly in the future.
            var target = new DateTime(now.Year, now.Month, now.Day, now.Hour, now.Minute, 1, DateTimeKind.Utc);
            while (target <= now || target.Minute % 2 != 0) target = target.AddMinutes(1);

            double secs = (target - now).TotalSeconds;
            if (secs <= 0.05) return;
            Status = $"Waiting for the even-minute start window — {secs:0} s… (Cancel to stop)";
            await Task.Delay(TimeSpan.FromMilliseconds(Math.Min(500, secs * 1000)), token);
        }
        token.ThrowIfCancellationRequested();
    }

    public void Dispose()
    {
        _cts?.Cancel();
        _cts?.Dispose();
    }
}

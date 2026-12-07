using System;
using System.Globalization;
using System.Threading.Tasks;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using IcomRigControl.RigModel;
using IcomRigControl.Services;

namespace IcomRigControl.UI.ViewModels;

/// <summary>
/// "IC-705 Battery" window: an honest power readout from what the IC-705's CI-V actually
/// exposes — the <b>power source</b> (external vs battery pack, command 1A 0B) and the live
/// <b>supply voltage</b> (the Vd meter, already polled), with a low-voltage warning that only
/// applies while on battery. It deliberately shows NO charge percentage or "hours remaining":
/// the radio's fuel-gauge chip isn't on the CI-V bus, and a number interpolated from voltage
/// alone would be a guess (runtime needs the current draw, which CI-V doesn't give reliably).
/// Consumes only the Transceiver + SettingsService; receive-only, never keys.
/// </summary>
public partial class BatteryViewModel : ViewModelBase
{
    private readonly Transceiver _transceiver;
    private readonly SettingsService _settings;

    [ObservableProperty] private string _powerSourceText = "Unknown — click Refresh";
    [ObservableProperty] private bool _isOnBattery;
    [ObservableProperty] private double _voltageVolts;
    [ObservableProperty] private string _voltageText = "—";
    [ObservableProperty] private double _lowVoltageThreshold = 6.5;
    [ObservableProperty] private bool _isLowBattery;
    [ObservableProperty] private string _status =
        "Reads the IC-705's power source (external vs battery) and live supply voltage. " +
        "The low-voltage warning applies only on battery.";

    public BatteryViewModel(Transceiver transceiver, SettingsService settings)
    {
        _transceiver = transceiver;
        _settings = settings;
        _lowVoltageThreshold = settings.Load().BatteryLowVoltage;

        _transceiver.MeterUpdated += OnMeter;
        _transceiver.PowerSourceChanged += OnPowerSource;

        // Seed from whatever the radio has already reported.
        ApplyPowerSource(_transceiver.PowerSource);
        ApplyVoltage(_transceiver.SupplyVoltage);
    }

    /// Ask the radio which power source it's on (1A 0B). Voltage updates on its own from the
    /// meter poll loop, so there's nothing to request for that.
    [RelayCommand]
    private async Task Refresh()
    {
        if (!_transceiver.IsConnected)
        {
            Status = "Connect to the radio first.";
            return;
        }
        await _transceiver.ReadPowerSourceAsync();
        Status = "Requested the power source from the radio.";
    }

    /// Unsubscribe when the window closes, so the view-model can be collected.
    public void Detach()
    {
        _transceiver.MeterUpdated -= OnMeter;
        _transceiver.PowerSourceChanged -= OnPowerSource;
    }

    partial void OnLowVoltageThresholdChanged(double value)
    {
        var s = _settings.Load();                 // load-then-modify
        s.BatteryLowVoltage = value;
        _settings.Save(s);
        Recompute();
    }

    private void OnMeter(object? sender, MeterSnapshot snap) =>
        Dispatcher.UIThread.Post(() => ApplyVoltage(snap.SupplyVoltage));

    private void OnPowerSource(object? sender, PowerSource ps) =>
        Dispatcher.UIThread.Post(() => ApplyPowerSource(ps));

    private void ApplyVoltage(double volts)
    {
        VoltageVolts = volts;
        VoltageText = volts > 0
            ? volts.ToString("0.0", CultureInfo.InvariantCulture) + " V"
            : "—";
        Recompute();
    }

    private void ApplyPowerSource(PowerSource ps)
    {
        IsOnBattery = ps == PowerSource.Battery;
        PowerSourceText = ps switch
        {
            PowerSource.External => "External power supply",
            PowerSource.Battery => "Battery pack",
            _ => "Unknown — click Refresh"
        };
        Recompute();
    }

    // The warning is only meaningful on battery: on an external supply the voltage sits near
    // 13.8 V, which would otherwise look "fine" but tells you nothing about a battery.
    private void Recompute() =>
        IsLowBattery = IsOnBattery && VoltageVolts > 0 && VoltageVolts <= LowVoltageThreshold;
}

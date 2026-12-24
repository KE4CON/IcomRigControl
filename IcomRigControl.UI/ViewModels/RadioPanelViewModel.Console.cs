using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using IcomRigControl.RigModel;

namespace IcomRigControl.UI.ViewModels;

/// <summary>
/// The extra state the Console layout (<see cref="Views.ConsolePanelView"/>) shows: bar-meter lengths,
/// which transmit meter the second bar shows, the band and mode the radio is on (so their buttons can
/// light up), and the Console's own drawer state. The Classic layout does not use any of it.
/// </summary>
public partial class RadioPanelViewModel
{
    /// Modes the Console's mode row offers: every mode the Transceiver can set on this radio
    /// (DV only on the IC-705). The Classic drawer keeps its shorter <see cref="AvailableModes"/>.
    public ObservableCollection<string> ConsoleModes { get; } = new();

    /// The transmit meters the second bar can show, in button order.
    public ObservableCollection<TxMeterChoice> TxMeterChoices { get; } = new();

    /// Length of the S-meter bar, 0..1.
    [ObservableProperty]
    private double _sMeterFraction;

    /// True when the SIGNAL box shows the needle meter instead of the bar (Settings > Appearance >
    /// Signal meter; set by MainWindowViewModel from AppSettings.SignalMeterStyle). Both read SMeterFraction.
    [ObservableProperty]
    private bool _useNeedleMeter;

    /// The transmit meter the second bar shows.
    [ObservableProperty]
    private TxMeter _selectedTxMeter = TxMeter.Power;

    /// Length of the second bar, 0..1.
    [ObservableProperty]
    private double _txMeterFraction;

    /// The second bar's reading in its own unit (for example "50 W (50 %)").
    [ObservableProperty]
    private string _txMeterReading = "";

    /// The selected transmit meter's marks and name for the needle meter's inner scale, and one plain
    /// sentence on what it measures (shown under the meters).
    [ObservableProperty] private IReadOnlyList<MeterTick> _txMeterTicks = Array.Empty<MeterTick>();
    [ObservableProperty] private string _txMeterName = "";
    [ObservableProperty] private string _txMeterDescription = "";

    /// Where the needle points: the S-meter while receiving, the selected transmit meter while transmitting,
    /// like the meter on the radio's own screen.
    public double NeedleFraction => PttActive ? TxMeterFraction : SMeterFraction;

        [ObservableProperty] private string _txMeterScaleLow = "";
    [ObservableProperty] private string _txMeterScaleMid = "";
    [ObservableProperty] private string _txMeterScaleHigh = "";

    /// Label of the amateur band the radio is tuned inside ("20m"), or "" outside every band.
    [ObservableProperty]
    private string _currentBandLabel = "";

    /// Whether the Console's knob-and-switch strip is shown. Open by default: it is the Console's look.
    [ObservableProperty]
    private bool _consoleControlsExpanded = true;

    /// Whether the Console's "More controls" section (scan, duplex, band stacking, tones…) is shown.
    /// Opening it closes the knob strip and the other way round.
    [ObservableProperty]
    private bool _consoleMoreExpanded;

    private MeterSnapshot? _lastSnapshot;

    private void InitConsole()
    {
        foreach (var m in new[] { "LSB", "USB", "CW", "CW-R", "RTTY", "RTTY-R", "AM", "FM" })
            ConsoleModes.Add(m);
        if (IsIc705) ConsoleModes.Add("DV");

        foreach (var (meter, label) in new[]
                 {
                     (TxMeter.Power, "PO"), (TxMeter.Swr, "SWR"), (TxMeter.Alc, "ALC"),
                     (TxMeter.SupplyVoltage, "Vd"), (TxMeter.Current, "Id"),
                 })
            TxMeterChoices.Add(new TxMeterChoice(meter, label, this));

        UpdateTxMeterScale();
        UpdateCurrentBand(_transceiver.FrequencyHz);

        _transceiver.MeterUpdated += (_, snapshot) =>
            Dispatcher.UIThread.Post(() =>
            {
                _lastSnapshot = snapshot;
                SMeterFraction = MeterBars.SMeter(snapshot.SMeterS, snapshot.SMeterDbm + 73);
                UpdateTxMeterReading();
            });
        _transceiver.FrequencyChanged += (_, hz) =>
            Dispatcher.UIThread.Post(() => UpdateCurrentBand(hz));
    }

    partial void OnSMeterFractionChanged(double value) => OnPropertyChanged(nameof(NeedleFraction));
    partial void OnTxMeterFractionChanged(double value) => OnPropertyChanged(nameof(NeedleFraction));
    partial void OnPttActiveChanged(bool value)
    {
        OnPropertyChanged(nameof(NeedleFraction));
        OnPropertyChanged(nameof(NeedleCaption));
    }
    partial void OnTxMeterNameChanged(string value) => OnPropertyChanged(nameof(NeedleCaption));

    /// One line under the needle saying which scale the needle reads now, and which meter the inner scale is.
    public string NeedleCaption => NeedleCaptionFor(PttActive, TxMeterName);

    public static string NeedleCaptionFor(bool transmitting, string innerName) =>
        transmitting
            ? $"The needle is reading the inner scale ({innerName}) while you transmit."
            : $"The needle is reading S now. Inner scale: {innerName}, read while you transmit.";

    partial void OnSelectedTxMeterChanged(TxMeter value)
    {
        UpdateTxMeterScale();
        UpdateTxMeterReading();
        foreach (var c in TxMeterChoices) c.Refresh();
    }

    private void UpdateTxMeterScale()
    {
        var (low, mid, high) = MeterBars.ScaleLabels(SelectedTxMeter, _radioModel);
        TxMeterScaleLow = low;
        TxMeterScaleMid = mid;
        TxMeterScaleHigh = high;
        TxMeterTicks = MeterBars.Ticks(SelectedTxMeter, _radioModel);
        TxMeterName = MeterBars.ScaleName(SelectedTxMeter);
        TxMeterDescription = MeterBars.Description(SelectedTxMeter);
    }

    private void UpdateTxMeterReading()
    {
        if (_lastSnapshot is null) return;
        TxMeterFraction = MeterBars.Fraction(SelectedTxMeter, _lastSnapshot, _radioModel);
        TxMeterReading = MeterBars.ReadingText(SelectedTxMeter, _lastSnapshot, _radioModel);
    }

    private void UpdateCurrentBand(long hz)
    {
        var band = Bands.FirstOrDefault(b => hz >= b.LowHz && hz <= b.HighHz);
        CurrentBandLabel = band?.Label ?? "";
    }

    // The knob strip and "More controls" take turns, so the waterfall always keeps its room.
    partial void OnConsoleControlsExpandedChanged(bool value)
    {
        if (value) ConsoleMoreExpanded = false;
    }

    partial void OnConsoleMoreExpandedChanged(bool value)
    {
        if (value) ConsoleControlsExpanded = false;
    }

    [RelayCommand]
    private void SelectTxMeter(TxMeter meter) => SelectedTxMeter = meter;

    [RelayCommand]
    private void ToggleConsoleControls() => ConsoleControlsExpanded = !ConsoleControlsExpanded;

    [RelayCommand]
    private void ToggleConsoleMore() => ConsoleMoreExpanded = !ConsoleMoreExpanded;
}

/// <summary>One button of the Console's transmit-meter selector (PO / SWR / ALC / Vd / Id).</summary>
public partial class TxMeterChoice : ObservableObject
{
    private readonly RadioPanelViewModel _owner;

    public TxMeterChoice(TxMeter meter, string label, RadioPanelViewModel owner)
    {
        Meter = meter;
        Label = label;
        _owner = owner;
    }

    public TxMeter Meter { get; }
    public string Label { get; }

    /// True while this is the meter the bar shows.
    public bool IsSelected => _owner.SelectedTxMeter == Meter;

    internal void Refresh() => OnPropertyChanged(nameof(IsSelected));
}

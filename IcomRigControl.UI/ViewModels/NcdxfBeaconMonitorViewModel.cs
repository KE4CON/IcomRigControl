using System;
using System.Collections.ObjectModel;
using System.Threading.Tasks;
using Avalonia.Media;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using IcomRigControl.RigModel;
using IcomRigControl.Services;

namespace IcomRigControl.UI.ViewModels;

/// <summary>
/// One beacon's live row: who it is, and — once you tune a band and start listening —
/// the best signal this session has heard from it, so the table doubles as a
/// propagation snapshot by region.
/// </summary>
public partial class BeaconRow : ObservableObject
{
    public int Slot { get; }
    public string Callsign { get; }
    public string Location { get; }
    public string Region { get; }
    /// Station latitude/longitude (from the beacon's Maidenhead grid), for the world map.
    public double Latitude { get; }
    public double Longitude { get; }

    /// True while this beacon is the one transmitting on the tuned band right now.
    [ObservableProperty] private bool _isCurrent;
    /// Best S-meter reading heard from this beacon this session (blank if none).
    [ObservableProperty] private string _bestSignal = "";
    /// When that best signal was heard (local time, blank if none).
    [ObservableProperty] private string _lastHeard = "";
    /// Color of the signal text: green = good path, amber = fair, red = weak, gray = none.
    [ObservableProperty] private IBrush _signalColor = Brushes.Gray;

    internal int BestS = -1; // raw best S-unit for comparison; -1 = never heard

    /// Green (strong, S7+), amber (fair, S4-6), red (weak, S1-3) — a propagation
    /// traffic-light so the table reads at a glance.
    public static IBrush ColorForSignal(int s) => s switch
    {
        >= 7 => new SolidColorBrush(Color.FromRgb(0x00, 0xff, 0x88)), // good
        >= 4 => new SolidColorBrush(Color.FromRgb(0xff, 0xcc, 0x33)), // fair
        >= 1 => new SolidColorBrush(Color.FromRgb(0xff, 0x66, 0x55)), // weak
        _ => Brushes.Gray,
    };

    public BeaconRow(NcdxfBeacon b)
    {
        Slot = b.Slot;
        Callsign = b.Callsign;
        Location = b.Location;
        Region = b.Region;
        Latitude = b.Latitude;
        Longitude = b.Longitude;
    }
}

/// <summary>
/// NCDXF/IARU International Beacon Project monitor. Shows which of the 18 beacons is
/// transmitting on each band right now, one-click tunes the radio to a band's beacon
/// frequency in CW, and — while tuned — tallies the strongest signal heard from each
/// beacon so you can read propagation by region. Consumes only the Transceiver (so
/// tuning still honors the usual state); the schedule math lives in
/// <see cref="NcdxfBeacons"/>. See CLAUDE.md "NCDXF beacon monitor".
/// </summary>
public partial class NcdxfBeaconMonitorViewModel : ViewModelBase, IDisposable
{
    private readonly Transceiver? _transceiver;
    private readonly DispatcherTimer _timer;

    public ObservableCollection<BeaconRow> Beacons { get; } = new();
    public ObservableCollection<NcdxfBand> Bands { get; } = new(NcdxfBeacons.Bands);
    /// The operator's own station location for the world map (empty if not set in Settings).
    public ObservableCollection<GeoPoint> ObserverPoint { get; } = new();

    /// Which band we've tuned to for signal tallying (null = just watching the clock).
    [ObservableProperty] private NcdxfBand? _tunedBand;
    [ObservableProperty] private string _tunedBandLabel = "Not tuned";
    /// "JA2IGY (Japan) on 20m" — the beacon currently up on the tuned band (or on 20m
    /// if not tuned, as a default reference).
    [ObservableProperty] private string _nowText = "";
    /// Seconds left in the current 10-second slot.
    [ObservableProperty] private int _countdown;
    [ObservableProperty] private string _status = "";

    public NcdxfBeaconMonitorViewModel(Transceiver? transceiver = null, double observerLat = 0, double observerLon = 0)
    {
        _transceiver = transceiver;
        foreach (var b in NcdxfBeacons.All) Beacons.Add(new BeaconRow(b));
        if (observerLat != 0 || observerLon != 0)
            ObserverPoint.Add(new GeoPoint(observerLat, observerLon));

        _timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        _timer.Tick += (_, _) => Tick();
        _timer.Start();
        Tick();
    }

    private void Tick()
    {
        DateTime utc = DateTime.UtcNow;
        // The band whose "current beacon" drives the row highlight + signal tally: the
        // tuned band if we have one, else 20m as a reference display.
        int bandIndex = TunedBand?.Index ?? 0;
        string bandLabel = TunedBand?.Label ?? NcdxfBeacons.Bands[bandIndex].Label;

        NcdxfBeacon current = NcdxfBeacons.CurrentBeacon(bandIndex, utc);
        Countdown = NcdxfBeacons.SecondsLeftInSlot(utc);
        NowText = $"{current.Callsign} ({current.Location}) on {bandLabel}";

        foreach (var row in Beacons)
            row.IsCurrent = row.Slot == current.Slot;

        // Attribute a signal reading to the beacon that's up now, but only in the
        // steady middle of its 10-second slot (after the callsign ID / before the
        // next beacon), and only when actually tuned and connected.
        if (TunedBand is not null && _transceiver is { IsConnected: true })
        {
            int secIntoSlot = NcdxfBeacons.SlotSeconds - Countdown; // 0..9
            if (secIntoSlot is >= 3 and <= 8)
            {
                int s = _transceiver.SMeterS;
                var row = Beacons[current.Slot];
                if (s > row.BestS)
                {
                    row.BestS = s;
                    row.BestSignal = s <= 0 ? "" : $"S{s} ({_transceiver.SMeterDbm:0} dBm)";
                    row.SignalColor = BeaconRow.ColorForSignal(s);
                    row.LastHeard = DateTime.Now.ToString("HH:mm:ss");
                }
            }
        }
    }

    [RelayCommand]
    private async Task TuneBand(NcdxfBand band)
    {
        if (band is null) return;
        if (_transceiver is not { IsConnected: true })
        {
            Status = "Connect to the radio first, then tune a beacon band.";
            return;
        }
        try
        {
            await _transceiver.SetFrequencyAsync(band.FrequencyHz);
            await _transceiver.SetModeAsync("CW");
            TunedBand = band;
            TunedBandLabel = $"Listening on {band.Label} ({band.FrequencyHz / 1_000_000.0:0.000} MHz, CW)";
            Status = $"Tuned to the {band.Label} beacon frequency. Watch the table for signals by region.";
        }
        catch (Exception ex)
        {
            Status = $"Couldn't tune: {ex.Message}";
        }
    }

    [RelayCommand]
    private void StopTuning()
    {
        TunedBand = null;
        TunedBandLabel = "Not tuned";
        Status = "Stopped signal tallying. Still showing the live schedule.";
    }

    [RelayCommand]
    private void OpenMap() =>
        new Views.NcdxfMapWindow { DataContext = this }.Show();

    [RelayCommand]
    private void ResetSignals()
    {
        foreach (var row in Beacons)
        {
            row.BestS = -1;
            row.BestSignal = "";
            row.LastHeard = "";
            row.SignalColor = Brushes.Gray;
        }
        Status = "Cleared the signal tally.";
    }

    public void Dispose() => _timer.Stop();
}

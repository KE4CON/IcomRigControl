using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Globalization;
using System.Threading.Tasks;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using IcomRigControl.CivEngine;
using IcomRigControl.RigModel;
using IcomRigControl.Services;

namespace IcomRigControl.UI.ViewModels;

/// <summary>
/// GPS / D-PRS panel for the IC-705: shows the radio's own GPS fix (command 23 00)
/// and a live list of received D-PRS stations (command 20 03, decoded from DV). Each
/// station has an "aprs.fi" link — the map substitute, exactly like the HF APRS
/// window (no in-app map). Consumes only the Transceiver; it is purely receive/read,
/// so nothing here keys the radio. All byte layouts are grounded on the IC-705 CI-V
/// Reference (pp.23-25); see CLAUDE.md "SCOPE REVERSAL 2026-12-04". IC-705 only.
/// </summary>
public partial class GpsDPrsViewModel : ViewModelBase
{
    private readonly Transceiver _transceiver;
    private readonly SettingsService _settings;
    private readonly Dictionary<string, DPrsStationRow> _byCall = new();

    public ObservableCollection<DPrsStationRow> Stations { get; } = new();

    [ObservableProperty] private string _myPosition = "—";
    [ObservableProperty] private string _myDetails = "";
    [ObservableProperty] private string _myGrid = "";
    [ObservableProperty] private bool _hasMyFix;
    [ObservableProperty] private bool _autoRx;
    [ObservableProperty] private string _status =
        "IC-705 GPS / D-PRS. Click \"Read my GPS\" for your own fix, or turn on Auto RX to collect D-PRS stations as they are heard on DV.";

    // ── Transmit (D-PRS beacon) ──────────────────────────────────────────────────
    // GPS source: 0=OFF, 1=Internal GPS, 2=Manual. GPS TX mode: 0=OFF, 1=D-PRS, 2=NMEA.
    [ObservableProperty] private int _gpsSourceIndex;
    [ObservableProperty] private int _gpsTxModeIndex;
    [ObservableProperty] private string _dprsSymbol = "/>";
    [ObservableProperty] private int _dprsSsid = 9;
    [ObservableProperty] private string _dprsComment = "";
    [ObservableProperty] private string _manualLat = "";
    [ObservableProperty] private string _manualLon = "";
    [ObservableProperty] private string _txStatus = "";

    private double? _myLat, _myLon;

    public GpsDPrsViewModel(Transceiver transceiver, SettingsService settings)
    {
        _transceiver = transceiver;
        _settings = settings;
        var s = settings.Load();
        _dprsSymbol = string.IsNullOrEmpty(s.DPrsSymbol) ? "/>" : s.DPrsSymbol;
        _dprsSsid = s.DPrsSsid;
        _dprsComment = s.DPrsComment;
        _transceiver.MyPositionReceived += OnMyPosition;
        _transceiver.DPrsStationReceived += OnStation;
    }

    private bool Connected => _transceiver.IsConnected;

    private bool Require()
    {
        if (Connected) return true;
        Status = "Connect to the radio first.";
        return false;
    }

    [RelayCommand]
    private async Task ReadMyGps()
    {
        if (!Require()) return;
        await _transceiver.ReadMyPositionAsync();
        Status = "Requested the radio's own GPS position.";
    }

    [RelayCommand]
    private async Task ReadLastStation()
    {
        if (!Require()) return;
        await _transceiver.ReadDvRxPositionAsync();
        Status = "Requested the last received D-PRS station.";
    }

    partial void OnAutoRxChanged(bool value)
    {
        if (!Connected) { Status = "Connect to the radio first."; return; }
        // The radio's DV data output (20 00 00) pushes received DV data, including the
        // D-PRS position frames (20 03 02 xx) we decode here.
        _ = _transceiver.SetAutoDvRxCallAsync(value);
        Status = value
            ? "Auto RX ON — D-PRS stations appear below as they are heard on DV."
            : "Auto RX OFF.";
    }

    private void OnMyPosition(object? sender, MyPosition pos) => Dispatcher.UIThread.Post(() =>
    {
        HasMyFix = pos.HasFix;
        if (!pos.HasFix)
        {
            MyPosition = "No GPS fix";
            MyDetails = "The radio has not reported a position. Check that GPS is on in the radio's menu and has a fix.";
            MyGrid = "";
            _myLat = _myLon = null;
            Status = "The radio reported no GPS fix.";
            return;
        }
        _myLat = pos.Latitude;
        _myLon = pos.Longitude;
        MyPosition = FormatLatLon(pos.Latitude!.Value, pos.Longitude!.Value);
        MyDetails = DetailLine(pos.AltitudeMeters, pos.CourseDegrees, pos.SpeedKmh, pos.TimestampUtc);
        string? grid = MaidenheadLocator.FromLatLon(pos.Latitude!.Value, pos.Longitude!.Value);
        MyGrid = grid is null ? "" : $"Grid: {grid}";
        Status = $"Own GPS fix read at {DateTime.Now:HH:mm:ss}.";
    });

    private void OnStation(object? sender, DPrsStation st) => Dispatcher.UIThread.Post(() =>
    {
        if (!st.HasData) return;
        string now = DateTime.Now.ToString("HH:mm:ss");
        if (!_byCall.TryGetValue(st.Callsign, out var row))
        {
            row = new DPrsStationRow(st.Callsign);
            _byCall[st.Callsign] = row;
            Stations.Insert(0, row);
        }
        row.LastHeard = now;
        row.Symbol = st.Symbol;
        row.Position = st.Latitude is { } la && st.Longitude is { } lo ? FormatLatLon(la, lo) : "—";
        row.Details = DetailLine(st.AltitudeMeters, st.CourseDegrees, st.SpeedKmh, st.TimestampUtc);
        Status = $"Heard {st.Callsign} at {now}.";
    });

    // ── Transmit (D-PRS beacon) commands ─────────────────────────────────────────

    /// Apply the GPS source (OFF / Internal GPS / Manual) — command 1A 05 0281.
    [RelayCommand]
    private async Task ApplyGpsSource()
    {
        if (!Require()) return;
        byte v = GpsSourceIndex switch
        {
            1 => CivCommands.GpsSelectOn,
            2 => CivCommands.GpsSelectManual,
            _ => CivCommands.GpsSelectOff,
        };
        await _transceiver.SetGpsSelectAsync(v);
        TxStatus = $"GPS source set to {(GpsSourceIndex switch { 1 => "Internal GPS", 2 => "Manual", _ => "OFF" })}.";
    }

    /// Apply the GPS TX mode (OFF / D-PRS / NMEA) — command 1A 05 0287. Enabling a
    /// non-OFF mode lets the radio beacon on its own, so it is refused while TX-Inhibit
    /// is on; the picker snaps back to OFF if refused.
    [RelayCommand]
    private async Task ApplyGpsTxMode()
    {
        if (!Require()) return;
        byte v = GpsTxModeIndex switch
        {
            1 => CivCommands.GpsTxDPrs,
            2 => CivCommands.GpsTxNmea,
            _ => CivCommands.GpsTxOff,
        };
        bool ok = await _transceiver.SetGpsTxModeAsync(v);
        if (!ok)
        {
            GpsTxModeIndex = 0;
            TxStatus = "Refused: Receive-Only (TX-Inhibit) is on, so position beaconing can't be enabled. Clear TX-Inhibit on the dashboard first.";
            return;
        }
        TxStatus = GpsTxModeIndex == 0
            ? "GPS TX Mode OFF — the radio will not beacon its position."
            : $"GPS TX Mode set to {(GpsTxModeIndex == 1 ? "D-PRS" : "NMEA")}. In DV mode the radio will now beacon its position.";
    }

    /// Write the D-PRS identity (symbol + SSID + comment) to the radio.
    [RelayCommand]
    private async Task SetIdentity()
    {
        if (!Require()) return;
        int ssid = Math.Clamp(DprsSsid, 0, 15);
        await _transceiver.SetDPrsSymbolAsync(string.IsNullOrEmpty(DprsSymbol) ? "/>" : DprsSymbol);
        await _transceiver.SetDPrsSsidAsync((byte)(ssid + 1));   // code: 01=(-0), 02=-1 … 16=-15
        await _transceiver.SetDPrsCommentAsync(DprsComment ?? "");
        Persist(s => { s.DPrsSymbol = DprsSymbol; s.DPrsSsid = ssid; s.DPrsComment = DprsComment ?? ""; });
        TxStatus = $"D-PRS identity set (symbol \"{DprsSymbol}\", SSID -{ssid}).";
    }

    /// Copy the last read GPS fix into the manual-position boxes.
    [RelayCommand]
    private void UseMyFixAsManual()
    {
        if (_myLat is not { } lat || _myLon is not { } lon) { TxStatus = "Read your GPS fix first (top of the window)."; return; }
        ManualLat = lat.ToString("F5", CultureInfo.InvariantCulture);
        ManualLon = lon.ToString("F5", CultureInfo.InvariantCulture);
        TxStatus = "Filled the manual position from your current GPS fix.";
    }

    /// Write the manually-entered position (1A 05 0286) from the Lat/Lon boxes.
    [RelayCommand]
    private async Task SetManualPosition()
    {
        if (!Require()) return;
        if (!TryParseLatLon(ManualLat, out double lat, -90, 90) ||
            !TryParseLatLon(ManualLon, out double lon, -180, 180))
        {
            TxStatus = "Enter a latitude (-90..90) and longitude (-180..180) in decimal degrees, e.g. 41.85 and -87.65.";
            return;
        }
        await _transceiver.SetManualPositionAsync(lat, lon);
        TxStatus = $"Manual position written ({lat:F5}, {lon:F5}). Set GPS source to Manual for the radio to beacon it.";
    }

    private static bool TryParseLatLon(string? text, out double value, double min, double max)
    {
        value = 0;
        return double.TryParse((text ?? "").Trim(), System.Globalization.NumberStyles.Float,
                   CultureInfo.InvariantCulture, out value) && value >= min && value <= max;
    }

    private void Persist(Action<AppSettings> mutate)
    {
        var s = _settings.Load();
        mutate(s);
        _settings.Save(s);
    }

    /// Set the station's Maidenhead grid (AppSettings.MyGrid) from the last-read GPS fix.
    /// MyGrid feeds the QSO logger, contest multipliers, and the WSPR beacon, so one click
    /// here keeps the whole station's grid correct wherever you operate. Read/compute only —
    /// nothing keys the radio.
    [RelayCommand]
    private void SetGridFromGps()
    {
        if (_myLat is not { } lat || _myLon is not { } lon)
        {
            Status = "Read your GPS fix first (click \"Read my GPS\").";
            return;
        }
        string? grid = MaidenheadLocator.FromLatLon(lat, lon);
        if (grid is null) { Status = "Could not work out a grid from that position."; return; }
        Persist(s => s.MyGrid = grid);
        Status = $"Saved your station grid as {grid}. It now applies to logging, contests, and the WSPR beacon.";
    }

    /// Open the radio's own position on OpenStreetMap at those coordinates.
    [RelayCommand]
    private void OpenMyPositionMap()
    {
        if (_myLat is not { } lat || _myLon is not { } lon) { Status = "No own-position fix to map yet."; return; }
        try
        {
            string url = string.Format(CultureInfo.InvariantCulture,
                "https://www.openstreetmap.org/?mlat={0:F5}&mlon={1:F5}#map=12/{0:F5}/{1:F5}", lat, lon);
            Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
        }
        catch (Exception ex) { Status = $"Could not open map: {ex.Message}"; }
    }

    /// Open the station on aprs.fi (the map substitute — same as the HF APRS window).
    [RelayCommand]
    private void OpenInAprsFi(DPrsStationRow? row)
    {
        if (row is null) return;
        try
        {
            // The callsign comes off-air (untrusted) — URL-encode before handing to the OS.
            string call = Uri.EscapeDataString(row.Callsign);
            Process.Start(new ProcessStartInfo($"https://aprs.fi/#!call={call}") { UseShellExecute = true });
        }
        catch (Exception ex) { Status = $"Could not open aprs.fi: {ex.Message}"; }
    }

    private static string FormatLatLon(double lat, double lon)
    {
        char ns = lat >= 0 ? 'N' : 'S';
        char ew = lon >= 0 ? 'E' : 'W';
        return string.Format(CultureInfo.InvariantCulture, "{0:F5}°{1}, {2:F5}°{3}",
            Math.Abs(lat), ns, Math.Abs(lon), ew);
    }

    private static string DetailLine(double? altM, int? course, double? speed, DateTime? utc)
    {
        var parts = new List<string>();
        if (altM is { } a) parts.Add($"{a:F0} m ({a * 3.28084:F0} ft)");
        if (course is { } c) parts.Add($"{c}°");
        if (speed is { } s && s > 0) parts.Add($"{s:F1} km/h");
        if (utc is { } t) parts.Add($"{t:yyyy-MM-dd HH:mm:ss}Z");
        return string.Join("   ·   ", parts);
    }

    public void Detach()
    {
        _transceiver.MyPositionReceived -= OnMyPosition;
        _transceiver.DPrsStationReceived -= OnStation;
    }
}

public partial class DPrsStationRow : ObservableObject
{
    public string Callsign { get; }

    [ObservableProperty] private string _lastHeard = "";
    [ObservableProperty] private string _symbol = "";
    [ObservableProperty] private string _position = "—";
    [ObservableProperty] private string _details = "";

    public DPrsStationRow(string callsign) => Callsign = callsign;
}

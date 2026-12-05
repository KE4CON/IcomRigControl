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
    private readonly Dictionary<string, DPrsStationRow> _byCall = new();

    public ObservableCollection<DPrsStationRow> Stations { get; } = new();

    [ObservableProperty] private string _myPosition = "—";
    [ObservableProperty] private string _myDetails = "";
    [ObservableProperty] private bool _hasMyFix;
    [ObservableProperty] private bool _autoRx;
    [ObservableProperty] private string _status =
        "IC-705 GPS / D-PRS. Click \"Read my GPS\" for your own fix, or turn on Auto RX to collect D-PRS stations as they are heard on DV.";

    private double? _myLat, _myLon;

    public GpsDPrsViewModel(Transceiver transceiver)
    {
        _transceiver = transceiver;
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
            _myLat = _myLon = null;
            Status = "The radio reported no GPS fix.";
            return;
        }
        _myLat = pos.Latitude;
        _myLon = pos.Longitude;
        MyPosition = FormatLatLon(pos.Latitude!.Value, pos.Longitude!.Value);
        MyDetails = DetailLine(pos.AltitudeMeters, pos.CourseDegrees, pos.SpeedKmh, pos.TimestampUtc);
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

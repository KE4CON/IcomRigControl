using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using IcomRigControl.RigModel;
using IcomRigControl.Services;

namespace IcomRigControl.UI.ViewModels;

/// <summary>
/// "Net Control" window: an operating aid for the net control operator (NCO) running a
/// directed net. Keeps a live roster of check-ins (call, name, location, priority, traffic,
/// a "called" flag), shows a running tally, and exports the net as a plain-text/CSV report or
/// as an ICS 309 communications log. Receive/log-only — nothing here keys the radio. Consumes
/// only RigModel (the Transceiver, read-only, for the current frequency) + Services; a per-row
/// "Log QSO" uses the shared QsoLogger (backup-of-record discipline — the local log).
/// </summary>
public partial class NetControlViewModel : ViewModelBase
{
    private readonly Transceiver _tx;
    private readonly SettingsService _settings;
    private readonly QsoLogger? _qsoLogger;

    private DateTime _startedUtc = DateTime.UtcNow;

    public ObservableCollection<NetCheckIn> CheckIns { get; } = new();

    /// Priorities for the add-form picker, lowest first.
    public IReadOnlyList<CheckInPriority> Priorities { get; } =
        new[] { CheckInPriority.Routine, CheckInPriority.Welfare, CheckInPriority.Priority, CheckInPriority.Emergency };

    // Net header (persisted in AppSettings, load-then-modify).
    [ObservableProperty] private string _netName = "";
    [ObservableProperty] private string _netControlCall = "";
    [ObservableProperty] private string _preamble = "";
    [ObservableProperty] private string _closing = "";

    // New check-in form.
    [ObservableProperty] private string _newCall = "";
    [ObservableProperty] private string _newName = "";
    [ObservableProperty] private string _newLocation = "";
    [ObservableProperty] private CheckInPriority _newPriority = CheckInPriority.Routine;
    [ObservableProperty] private bool _newHasTraffic;
    [ObservableProperty] private string _newComment = "";

    [ObservableProperty] private string _summary = "No check-ins yet.";
    [ObservableProperty] private string _status = "";

    public NetControlViewModel(Transceiver transceiver, SettingsService settings, QsoLogger? qsoLogger = null)
    {
        _tx = transceiver;
        _settings = settings;
        _qsoLogger = qsoLogger;

        var s = _settings.Load();
        NetName = string.IsNullOrWhiteSpace(s.NetName) ? "" : s.NetName;
        NetControlCall = FirstNonBlank(s.NetControlCall, s.MyCallsign, s.AprsCallsign, s.DxClusterLoginCall);
        Preamble = s.NetPreamble;
        Closing = s.NetClosing;
        RefreshSummary();
    }

    private static string FirstNonBlank(params string?[] values)
        => values.FirstOrDefault(v => !string.IsNullOrWhiteSpace(v))?.Trim().ToUpperInvariant() ?? "";

    private void RefreshSummary()
        => Summary = CheckIns.Count == 0 ? "No check-ins yet." : NetLog.SummaryLine(NetLog.Summarize(CheckIns));

    /// <summary>Persists the net header fields without disturbing any other setting.</summary>
    private void PersistHeader()
    {
        var s = _settings.Load();
        s.NetName = NetName?.Trim() ?? "";
        s.NetControlCall = NetLog.NormalizeCall(NetControlCall);
        s.NetPreamble = Preamble ?? "";
        s.NetClosing = Closing ?? "";
        _settings.Save(s);
    }

    public NetSessionInfo SessionInfo()
        => new(NetName?.Trim() ?? "", NetControlCall ?? "", _tx.FrequencyHz, _startedUtc);

    [RelayCommand]
    private void SaveHeader()
    {
        PersistHeader();
        Status = "Net details saved.";
    }

    /// <summary>Adds a check-in from the form. Refuses a blank or already-checked-in callsign.</summary>
    [RelayCommand]
    private void AddCheckIn()
    {
        string call = NetLog.NormalizeCall(NewCall);
        if (call.Length == 0)
        {
            Status = "Type the station's callsign, then Add check-in.";
            return;
        }
        if (NetLog.IsDuplicate(CheckIns, call))
        {
            Status = $"{call} is already checked in. Use their row to update or re-call them.";
            return;
        }

        CheckIns.Add(new NetCheckIn(
            Callsign: call,
            TimeUtc: DateTime.UtcNow,
            Name: NewName?.Trim() ?? "",
            Location: NewLocation?.Trim() ?? "",
            Priority: NewPriority,
            HasTraffic: NewHasTraffic,
            Comment: NewComment?.Trim() ?? "",
            Acknowledged: false));

        string flags = (NewPriority != CheckInPriority.Routine ? " " + NetLog.PriorityLabel(NewPriority) : "")
                     + (NewHasTraffic ? " + traffic" : "");
        Status = $"Checked in {call}{flags}.";

        NewCall = ""; NewName = ""; NewLocation = ""; NewComment = "";
        NewPriority = CheckInPriority.Routine; NewHasTraffic = false;
        RefreshSummary();
    }

    /// <summary>Flips a station's "called / acknowledged" flag.</summary>
    [RelayCommand]
    private void ToggleAck(NetCheckIn? c)
    {
        if (c is null) return;
        int i = CheckIns.IndexOf(c);
        if (i < 0) return;
        CheckIns[i] = c with { Acknowledged = !c.Acknowledged };
        RefreshSummary();
        Status = CheckIns[i].Acknowledged ? $"Marked {c.Callsign} called." : $"{c.Callsign} set back to waiting.";
    }

    /// <summary>Flips a station's "has traffic" flag (if they pass or have cleared traffic).</summary>
    [RelayCommand]
    private void ToggleTraffic(NetCheckIn? c)
    {
        if (c is null) return;
        int i = CheckIns.IndexOf(c);
        if (i < 0) return;
        CheckIns[i] = c with { HasTraffic = !c.HasTraffic };
        RefreshSummary();
    }

    [RelayCommand]
    private void Remove(NetCheckIn? c)
    {
        if (c is null || !CheckIns.Contains(c)) return;
        CheckIns.Remove(c);
        RefreshSummary();
        Status = $"Removed {c.Callsign}.";
    }

    /// <summary>Logs a check-in to this app's own QSO log (the backup of record), if a logger is available.</summary>
    [RelayCommand]
    private void LogQso(NetCheckIn? c)
    {
        if (c is null) return;
        if (_qsoLogger is null)
        {
            Status = "QSO logging isn't available from here.";
            return;
        }
        try
        {
            string notes = NetLog.CheckInSubject(c);
            if (!string.IsNullOrWhiteSpace(NetName)) notes = $"{NetName!.Trim()} · {notes}";
            _qsoLogger.LogQso(c.Callsign, "59", "59", name: string.IsNullOrWhiteSpace(c.Name) ? null : c.Name,
                notes: notes);
            Status = $"Logged {c.Callsign} to the QSO log.";
        }
        catch (Exception ex)
        {
            Status = $"Could not log {c.Callsign}: {ex.Message}";
        }
    }

    /// <summary>Clears the roster and starts the net timer fresh (keeps the net name/NCO).</summary>
    [RelayCommand]
    private void StartNewNet()
    {
        CheckIns.Clear();
        _startedUtc = DateTime.UtcNow;
        RefreshSummary();
        Status = "Started a new net — the roster is clear.";
    }

    // ---- Export rendering (the window's save handlers call these) ----

    public string RenderReportText() => NetLog.ToText(SessionInfo(), CheckIns);
    public string RenderReportCsv() => NetLog.ToCsv(SessionInfo(), CheckIns);

    private Ics309Header Ics309Header()
    {
        string nco = NetLog.NormalizeCall(NetControlCall);
        return new Ics309Header(
            IncidentName: string.IsNullOrWhiteSpace(NetName) ? "Net" : NetName!.Trim(),
            OperatorName: nco,
            StationId: nco,
            OperationalPeriodFrom: _startedUtc,
            OperationalPeriodTo: DateTime.UtcNow,
            PreparedUtc: DateTime.UtcNow);
    }

    public string RenderIcs309Text()
        => Ics309Exporter.ToText(Ics309Header(), NetLog.ToIcs309Entries(CheckIns, NetControlCall));

    public string RenderIcs309Csv()
        => Ics309Exporter.ToCsv(Ics309Header(), NetLog.ToIcs309Entries(CheckIns, NetControlCall));

    public string SuggestedBaseName
    {
        get
        {
            string name = string.IsNullOrWhiteSpace(NetName) ? "net" : NetName!.Trim();
            var cleaned = new string(name.Select(ch => char.IsLetterOrDigit(ch) ? ch : '_').ToArray());
            return $"net_{cleaned}_{_startedUtc:yyyyMMdd_HHmm}";
        }
    }

    public void ReportSaved(string path) => Status = $"Saved to {path}";
    public void ReportError(string message) => Status = message;
}

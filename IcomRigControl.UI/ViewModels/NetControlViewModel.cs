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
    private readonly NetSessionStore? _store;

    private DateTime _startedUtc = DateTime.UtcNow;
    // The net's frequency: taken from the radio at the first check-in (or from the saved file
    // when a net is picked up again), so a report saved later still names the net's frequency
    // even if the operator has tuned away. 0 = not known yet; the live frequency is used then.
    private long _netFrequencyHz;
    private bool _restoring;

    public ObservableCollection<NetCheckIn> CheckIns { get; } = new();

    /// Finished nets kept on disk, newest first (empty when there is no store).
    public ObservableCollection<PastNet> PastNets { get; } = new();

    [ObservableProperty] private PastNet? _selectedPastNet;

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

    /// <param name="store">Where the roster is kept on disk. When given, every change is saved
    /// at once and a net left open (program closed, crash, power cut) is picked up again here.
    /// Null keeps the roster in memory only (tests, design view).</param>
    public NetControlViewModel(Transceiver transceiver, SettingsService settings, QsoLogger? qsoLogger = null,
        NetSessionStore? store = null)
    {
        _tx = transceiver;
        _settings = settings;
        _qsoLogger = qsoLogger;
        _store = store;

        var s = _settings.Load();
        NetName = string.IsNullOrWhiteSpace(s.NetName) ? "" : s.NetName;
        NetControlCall = FirstNonBlank(s.NetControlCall, s.MyCallsign, s.AprsCallsign, s.DxClusterLoginCall);
        Preamble = s.NetPreamble;
        Closing = s.NetClosing;

        PickUpSavedNet();
        RefreshPastNets();
        CheckIns.CollectionChanged += (_, _) => SaveRoster();
        RefreshSummary();
    }

    /// <summary>Puts a net that was still open on disk back on screen.</summary>
    private void PickUpSavedNet()
    {
        if (_store is null) return;
        var (net, error) = _store.LoadCurrent();
        if (net is not null && net.CheckIns.Count > 0)
        {
            LoadIntoRoster(net);
            Status = $"Picked up the net you were running (started {net.StartedUtc:HHmm} UTC, " +
                     $"{net.CheckIns.Count} check-in{(net.CheckIns.Count == 1 ? "" : "s")}). Nothing was lost.";
        }
        if (error is not null)
            Status = error;
    }

    private void LoadIntoRoster(NetSessionRecord net)
    {
        _restoring = true;
        try
        {
            CheckIns.Clear();
            foreach (NetCheckIn c in net.CheckIns) CheckIns.Add(c);
        }
        finally
        {
            _restoring = false;
        }
        _startedUtc = net.StartedUtc;
        _netFrequencyHz = net.FrequencyHz;
        if (!string.IsNullOrWhiteSpace(net.NetName)) NetName = net.NetName;
        if (!string.IsNullOrWhiteSpace(net.NetControlCall)) NetControlCall = net.NetControlCall;
    }

    private void RefreshPastNets()
    {
        PastNets.Clear();
        if (_store is null) return;
        foreach (PastNet p in _store.ListHistory()) PastNets.Add(p);
    }

    /// <summary>The net as it stands, in the form the store writes.</summary>
    public NetSessionRecord CurrentRecord()
    {
        var info = SessionInfo();
        return new NetSessionRecord(info.NetName, NetLog.NormalizeCall(info.NetControlCall), info.FrequencyHz,
            _startedUtc, CheckIns.ToList());
    }

    /// <summary>Writes the roster to disk after a change. A failure is shown, never thrown.</summary>
    private void SaveRoster()
    {
        if (_store is null || _restoring) return;
        string? error = _store.SaveCurrent(CurrentRecord());
        if (error is not null)
            Status = "Warning: " + error + " The roster on screen is still here — save a net report as a copy.";
    }

    // The net's name and NCO call are part of the saved roster, so a change is saved too.
    partial void OnNetNameChanged(string value) { if (CheckIns.Count > 0) SaveRoster(); }
    partial void OnNetControlCallChanged(string value) { if (CheckIns.Count > 0) SaveRoster(); }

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
        => new(NetName?.Trim() ?? "", NetControlCall ?? "", _netFrequencyHz > 0 ? _netFrequencyHz : _tx.FrequencyHz, _startedUtc);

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

        if (_netFrequencyHz <= 0 && _tx.FrequencyHz > 0) _netFrequencyHz = _tx.FrequencyHz;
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

    /// <summary>
    /// Closes the net: moves it into the history of past nets (when it has check-ins), then
    /// clears the roster and starts the net timer fresh (keeps the net name/NCO). If the net
    /// cannot be moved into history, the roster is NOT cleared, so nothing is lost.
    /// </summary>
    [RelayCommand]
    private void StartNewNet()
    {
        int count = CheckIns.Count;
        if (!CloseCurrentNet()) return;
        ClearForNewNet();
        Status = count > 0
            ? $"Net closed and kept in Past nets ({count} check-in{(count == 1 ? "" : "s")}). The roster is clear for a new net."
            : "Started a new net — the roster is clear.";
    }

    /// <summary>Moves the net on screen into history. False (with Status set) if that failed.</summary>
    private bool CloseCurrentNet()
    {
        if (_store is null || CheckIns.Count == 0)
        {
            _store?.Archive(CurrentRecord(), DateTime.UtcNow); // clears an empty in-progress file
            return true;
        }
        string? error = _store.Archive(CurrentRecord(), DateTime.UtcNow);
        if (error is not null)
        {
            Status = error + " The roster was left as it is.";
            return false;
        }
        RefreshPastNets();
        return true;
    }

    private void ClearForNewNet()
    {
        _restoring = true;
        try { CheckIns.Clear(); }
        finally { _restoring = false; }
        _startedUtc = DateTime.UtcNow;
        _netFrequencyHz = 0;
        RefreshSummary();
    }

    /// <summary>
    /// Opens a past net from history so it can be read, exported again or continued. The net
    /// on screen is closed into history first, so it is never lost.
    /// </summary>
    [RelayCommand]
    private void OpenPastNet()
    {
        if (_store is null) return;
        PastNet? past = SelectedPastNet;
        if (past is null)
        {
            Status = "Pick a net from the Past nets list first.";
            return;
        }
        var (net, error) = _store.LoadPast(past);
        if (net is null)
        {
            Status = $"Could not open that net: {error}";
            return;
        }
        if (!CloseCurrentNet()) return;
        LoadIntoRoster(net);
        SaveRoster();
        RefreshSummary();
        SelectedPastNet = null;
        Status = $"Opened {past.Label}. It is the current net again; Close net puts it back in Past nets.";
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

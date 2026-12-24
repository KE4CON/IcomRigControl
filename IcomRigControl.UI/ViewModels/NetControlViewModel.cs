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
/// as an ICS 309 communications log. Nothing here keys the radio: the only radio command is
/// "Go to net" (tune only, through Services' NetTuner — see NetControlViewModel.Setups.cs).
/// Consumes only RigModel (the Transceiver) + Services; a per-row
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
    // What the program knows about stations from past nets and the member list (fill-in source).
    private IReadOnlyDictionary<string, NetRegular> _regulars = new Dictionary<string, NetRegular>();
    private IReadOnlyList<NetRegular> _members = Array.Empty<NetRegular>();
    // The values the last fill-in put in the form, so typing a different call replaces them
    // but never overwrites something the NCO typed.
    private NetRegular? _filledFrom;
    // The station marked as talking now (screen only, not saved).
    private string _talkingCall = "";

    /// The roster in check-in order — what is saved and exported.
    public ObservableCollection<NetCheckIn> CheckIns { get; } = new();

    /// The roster as shown: in the chosen order and narrowed by the find box.
    public ObservableCollection<NetCheckInRow> VisibleRows { get; } = new();

    /// Finished nets kept on disk, newest first (empty when there is no store).
    public ObservableCollection<PastNet> PastNets { get; } = new();

    [ObservableProperty] private PastNet? _selectedPastNet;

    /// Priorities for the add-form picker, lowest first.
    public IReadOnlyList<CheckInPriority> Priorities { get; } =
        new[] { CheckInPriority.Routine, CheckInPriority.Welfare, CheckInPriority.Priority, CheckInPriority.Emergency };

    /// Choices for the roster's "List by" picker.
    public IReadOnlyList<NetSortOrder> SortOrders { get; } =
        new[] { NetSortOrder.CheckInOrder, NetSortOrder.CallingOrder, NetSortOrder.Callsign };

    [ObservableProperty] private NetSortOrder _sortOrder = NetSortOrder.CheckInOrder;
    [ObservableProperty] private string _findText = "";
    [ObservableProperty] private string _regularHint = "";
    [ObservableProperty] private string _memberListInfo = "";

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
    [ObservableProperty] private string _newState = "";
    [ObservableProperty] private string _newCounty = "";
    [ObservableProperty] private bool _newMobile;
    [ObservableProperty] private bool _newQrp;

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
        LoadMembers();
        RefreshRegulars();
        CheckIns.CollectionChanged += (_, _) => { SaveRoster(); RefreshRows(); };
        RefreshRows();
        RefreshSummary();
        InitSavedNets();
    }

    private void LoadMembers()
    {
        if (_store is null) return;
        var (members, error) = _store.LoadMembers();
        _members = members;
        MemberListInfo = members.Count == 0 ? "" : $"Member list: {members.Count} station{(members.Count == 1 ? "" : "s")}.";
        if (error is not null) Status = error;
    }

    /// <summary>Rebuilds the fill-in lookup from past nets and the member list.</summary>
    private void RefreshRegulars()
    {
        if (_store is null) return;
        var (edits, error) = _store.LoadStationEdits();
        _regulars = NetLog.BuildRegulars(_store.LoadAllHistory(), _members, edits);
        if (error is not null) Status = error;
    }

    /// <summary>
    /// Picks up changes made in the station address book (called when it saves), so a
    /// correction there is what fills in at the next check-in.
    /// </summary>
    public void ReloadStations()
    {
        LoadMembers();
        RefreshRegulars();
    }

    /// <summary>Rebuilds the rows on screen from the roster, the sort order and the find box.</summary>
    private void RefreshRows()
    {
        VisibleRows.Clear();
        foreach (NetCheckIn c in NetLog.Order(CheckIns, SortOrder))
            if (NetLog.Matches(c, FindText))
                VisibleRows.Add(new NetCheckInRow(this, c, c.Callsign == _talkingCall));
    }

    partial void OnSortOrderChanged(NetSortOrder value) => RefreshRows();
    partial void OnFindTextChanged(string value) => RefreshRows();

    /// <summary>
    /// Fills the check-in form from what is known about the call (past nets, then the member
    /// list). Only empty fields, or fields an earlier fill-in wrote, are changed.
    /// </summary>
    partial void OnNewCallChanged(string value)
    {
        string call = NetLog.NormalizeCall(value);
        _regulars.TryGetValue(call, out NetRegular? r);
        NetRegular? before = _filledFrom;
        NewName = Fill(NewName, before?.Name, r?.Name);
        NewLocation = Fill(NewLocation, before?.Location, r?.Location);
        NewState = Fill(NewState, before?.State, r?.State);
        NewCounty = Fill(NewCounty, before?.County, r?.County);
        _filledFrom = r;
        RegularHint = r is null ? "" : NetLog.FillInHint(r);
    }

    private static string Fill(string current, string? previousFill, string? known)
    {
        bool mine = string.IsNullOrWhiteSpace(current) || (previousFill is not null && current == previousFill);
        if (!mine) return current;
        return known ?? "";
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
    partial void OnNetNameChanged(string value)
    {
        OnPropertyChanged(nameof(WindowTitle));
        if (CheckIns.Count > 0) SaveRoster();
    }

    /// <summary>Which open net this window holds (1 = the first). Several nets can be open at once.</summary>
    public int Slot => _store?.Slot ?? 1;

    /// <summary>The window's title: "Net Control — net name", so each open net's window can be told apart.</summary>
    public string WindowTitle
    {
        get
        {
            string name = string.IsNullOrWhiteSpace(NetName) ? $"net {Slot}" : NetName.Trim();
            return $"Net Control — {name}";
        }
    }

    /// <summary>True when the net on screen has at least one check-in (the window then keeps it open on disk when closed).</summary>
    public bool HasCheckIns => CheckIns.Count > 0;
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
            NetCheckIn existing = CheckIns.First(x => x.Callsign == call);
            if (!NetLog.CanCheckInAgain(existing))
            {
                Status = $"{call} is already checked in. Use their row to update or re-call them.";
                return;
            }
            // A station that had checked out (or was not heard) is back: same row, back in the net.
            Replace(existing, existing with
            {
                Status = CheckInStatus.Normal,
                Acknowledged = false,
                Priority = NewPriority > existing.Priority ? NewPriority : existing.Priority,
                HasTraffic = existing.HasTraffic || NewHasTraffic,
            });
            Status = $"{call} is back in the net.";
            ClearForm();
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
            Acknowledged: false,
            State: (NewState ?? "").Trim().ToUpperInvariant(),
            County: NewCounty?.Trim() ?? "",
            Mobile: NewMobile,
            Qrp: NewQrp,
            FrequencyHz: _tx.FrequencyHz > 0 ? _tx.FrequencyHz : 0,
            Mode: _tx.Mode ?? ""));

        string flags = (NewPriority != CheckInPriority.Routine ? " " + NetLog.PriorityLabel(NewPriority) : "")
                     + (NewHasTraffic ? " + traffic" : "");
        Status = $"Checked in {call}{flags}.";
        ClearForm();
    }

    private void ClearForm()
    {
        _filledFrom = null;
        NewCall = ""; NewName = ""; NewLocation = ""; NewComment = ""; NewState = ""; NewCounty = "";
        NewPriority = CheckInPriority.Routine; NewHasTraffic = false; NewMobile = false; NewQrp = false;
        RegularHint = "";
        RefreshSummary();
    }

    /// <summary>Swaps one check-in for an edited copy (which saves the net and redraws the rows).</summary>
    private bool Replace(NetCheckIn old, NetCheckIn updated)
    {
        int i = CheckIns.IndexOf(old);
        if (i < 0) return false;
        CheckIns[i] = updated;
        RefreshSummary();
        return true;
    }

    /// <summary>Sets a station's status from its row's Status menu.</summary>
    public void SetStatus(NetCheckIn c, CheckInStatus status)
    {
        if (!Replace(c, c with { Status = status })) return;
        if (!NetLog.IsInNet(c with { Status = status }) && _talkingCall == c.Callsign) _talkingCall = "";
        Status = $"{c.Callsign}: {NetLog.StatusLabel(status).ToLowerInvariant()}.";
    }

    /// <summary>Sets a station's role from its row's Role menu.</summary>
    public void SetRole(NetCheckIn c, NetRole role)
    {
        if (!Replace(c, c with { Role = role })) return;
        Status = role == NetRole.None ? $"{c.Callsign} has no role now." : $"{c.Callsign} is {NetLog.RoleLabel(role)}.";
    }

    /// <summary>Marks the station talking now (outlined on screen); clicking it again clears the mark.</summary>
    [RelayCommand]
    private void ToggleTalking(NetCheckIn? c)
    {
        if (c is null) return;
        _talkingCall = _talkingCall == c.Callsign ? "" : c.Callsign;
        RefreshRows();
    }

    /// <summary>Flips the station's MOBILE mark.</summary>
    [RelayCommand]
    private void ToggleMobile(NetCheckIn? c)
    {
        if (c is not null) Replace(c, c with { Mobile = !c.Mobile });
    }

    /// <summary>Flips the station's QRP mark.</summary>
    [RelayCommand]
    private void ToggleQrp(NetCheckIn? c)
    {
        if (c is not null) Replace(c, c with { Qrp = !c.Qrp });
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
        Status = !c.Acknowledged ? $"Marked {c.Callsign} called." : $"{c.Callsign} set back to waiting.";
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
        if (WriteToQsoLog(c, out string? error))
            Status = $"Logged {c.Callsign} to the QSO log.";
        else
            Status = $"Could not log {c.Callsign}: {error}";
    }

    /// <summary>Writes one check-in to the QSO log and marks it LOGGED. False (with the reason) on failure.</summary>
    private bool WriteToQsoLog(NetCheckIn c, out string? error)
    {
        error = null;
        try
        {
            string rst = NetLog.ReportFor(_tx.Mode);
            _qsoLogger!.LogQso(c.Callsign, rst, rst, name: string.IsNullOrWhiteSpace(c.Name) ? null : c.Name,
                notes: NetLog.QsoNotes(NetName, c), state: string.IsNullOrWhiteSpace(c.State) ? null : c.State);
            Replace(c, c with { Logged = true });
            return true;
        }
        catch (Exception ex)
        {
            error = ex.Message;
            return false;
        }
    }

    /// <summary>
    /// Logs every station worked to the QSO log in one step: skips stations already logged and
    /// stations marked not heard / no response, so it can be clicked again safely.
    /// </summary>
    [RelayCommand]
    private void LogAll()
    {
        if (_qsoLogger is null)
        {
            Status = "QSO logging isn't available from here.";
            return;
        }
        int logged = 0, skipped = 0;
        var failed = new List<string>();
        foreach (NetCheckIn c in CheckIns.ToList())
        {
            if (c.Logged || c.Status is CheckInStatus.NotHeard or CheckInStatus.NoResponse) { skipped++; continue; }
            if (WriteToQsoLog(c, out _)) logged++;
            else failed.Add(c.Callsign);
        }
        Status = $"Logged {logged} station{(logged == 1 ? "" : "s")} to the QSO log" +
                 (skipped > 0 ? $"; {skipped} skipped (already logged, not heard or no response)" : "") +
                 (failed.Count > 0 ? $". Could not log: {string.Join(", ", failed)}" : "") + ".";
    }

    /// <summary>
    /// Reads a member list (one station per line: call, name, location, state, county), keeps it
    /// for fill-in, and reports how many stations were read and any lines that were skipped.
    /// </summary>
    public void ImportMemberList(string text, string fileName)
    {
        var (members, problems) = NetLog.ParseMemberList(text);
        if (members.Count == 0)
        {
            Status = $"No callsigns were found in {fileName}." + (problems.Count > 0 ? " " + problems[0] : "");
            return;
        }
        if (_store is not null)
        {
            string? error = _store.SaveMembers(members);
            if (error is not null)
            {
                Status = error;
                return;
            }
        }
        _members = members;
        RefreshRegulars();
        if (_store is null)
            _regulars = NetLog.BuildRegulars(Array.Empty<NetSessionRecord>(), members);
        MemberListInfo = $"Member list: {members.Count} station{(members.Count == 1 ? "" : "s")}.";
        Status = $"Loaded {members.Count} station{(members.Count == 1 ? "" : "s")} from {fileName}." +
                 (problems.Count > 0 ? $" {problems.Count} line{(problems.Count == 1 ? " was" : "s were")} skipped: " +
                                       string.Join(" ", problems.Take(3)) + (problems.Count > 3 ? " …" : "") : "");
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
        RefreshRegulars();
        return true;
    }

    private void ClearForNewNet()
    {
        _restoring = true;
        try { CheckIns.Clear(); }
        finally { _restoring = false; }
        _startedUtc = DateTime.UtcNow;
        _netFrequencyHz = 0;
        _talkingCall = "";
        RefreshRows();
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
        int? elsewhere = _store.OtherSlotHolding(net);
        if (elsewhere is not null)
        {
            Status = "That net is already open in another Net Control window. Use that window, or close the net there first.";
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
    public string RenderAdif() => NetLog.ToAdif(SessionInfo(), CheckIns);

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

    /// <summary>
    /// Fills the window with a made-up net for the guide's picture (screenshot tool only; its
    /// folders are throw-away ones, so nothing real is touched). The calls are examples.
    /// </summary>
    public void SeedDemo()
    {
        var t = new DateTime(2026, 12, 23, 1, 0, 0, DateTimeKind.Utc);
        NetName = "Tuesday Night ARES Net";
        NetControlCall = "KE4CON";
        _startedUtc = t;
        _netFrequencyHz = 3_923_000;
        CheckIns.Clear();
        CheckIns.Add(new NetCheckIn("KE4CON", t, "Jim", "Knoxville", State: "TN", County: "Knox", Role: NetRole.NetControl, Acknowledged: true));
        CheckIns.Add(new NetCheckIn("W4ABC", t.AddMinutes(2), "Ann", "Maryville", State: "TN", County: "Blount", Priority: CheckInPriority.Priority, HasTraffic: true, Comment: "one message for the EOC"));
        CheckIns.Add(new NetCheckIn("K4XYZ", t.AddMinutes(3), "Bob", "Sevierville", State: "TN", County: "Sevier", Status: CheckInStatus.ShortTime, Mobile: true));
        CheckIns.Add(new NetCheckIn("N4QRP", t.AddMinutes(5), "Carol", "Oak Ridge", State: "TN", County: "Anderson", Qrp: true, Role: NetRole.Relay, Acknowledged: true, Logged: true));
        CheckIns.Add(new NetCheckIn("KJ4DEF", t.AddMinutes(7), "Dave", "Lenoir City", State: "TN", County: "Loudon", Status: CheckInStatus.CheckedOut, Acknowledged: true));
        _talkingCall = "W4ABC";
        SortOrder = NetSortOrder.CallingOrder;
        MemberListInfo = "Member list: 42 stations.";
        SeedDemoSetups();
        RefreshRows();
        RefreshSummary();
        Status = "Checked in KJ4DEF.";
    }

    public void ReportSaved(string path) => Status = $"Saved to {path}";
    public void ReportError(string message) => Status = message;
}

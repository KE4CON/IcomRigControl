using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using IcomRigControl.Services;

namespace IcomRigControl.UI.ViewModels;

/// <summary>
/// The station address book (net logging): every station that has checked in to your nets,
/// plus your member list, kept on this computer only. Look a station up, fix its details, add a
/// note or a station by hand. What is saved here is what fills in at that station's next
/// check-in, in every Net Control window. Nothing here touches the radio.
/// </summary>
public partial class StationBookViewModel : ViewModelBase
{
    private readonly NetSessionStore? _store;
    private IReadOnlyDictionary<string, NetRegular> _stations = new Dictionary<string, NetRegular>();
    private IReadOnlyList<NetStationEdit> _edits = Array.Empty<NetStationEdit>();

    /// <summary>Raised after a change is saved, so open Net Control windows refresh their fill-in.</summary>
    public event EventHandler? Changed;

    /// <summary>Raised when the form has been cleared for the next new station (the window puts the cursor in Call).</summary>
    public event EventHandler? ReadyForNextStation;

    public ObservableCollection<NetRegular> Rows { get; } = new();

    [ObservableProperty] private NetRegular? _selected;
    [ObservableProperty] private string _findText = "";
    [ObservableProperty] private string _summary = "";
    [ObservableProperty] private string _status = "";

    // The edit form.
    [ObservableProperty] private string _editCall = "";
    [ObservableProperty] private string _editName = "";
    [ObservableProperty] private string _editLocation = "";
    [ObservableProperty] private string _editCounty = "";
    [ObservableProperty] private string _editState = "";
    [ObservableProperty] private string _editNotes = "";
    [ObservableProperty] private string _editInfo = "Pick a station in the list, or click New station.";
    [ObservableProperty] private bool _isNewStation;

    public StationBookViewModel(NetSessionStore? store)
    {
        _store = store;
        Reload();
    }

    private void Reload(string? select = null)
    {
        if (_store is not null)
        {
            var (edits, error) = _store.LoadStationEdits();
            _edits = edits;
            var (stations, loadError) = _store.LoadStations();
            _stations = stations;
            if ((error ?? loadError) is string e) Status = e;
        }
        RefreshRows();
        int fromNets = _stations.Values.Count(r => r.NetsAttended > 0);
        int members = _stations.Values.Count(r => r.OnMemberList);
        int edited = _stations.Values.Count(r => r.Edited);
        Summary = _stations.Count == 0
            ? "No stations yet. Stations are added as they check in to your nets, or click New station."
            : $"{_stations.Count} station{(_stations.Count == 1 ? "" : "s")} · {fromNets} from past nets · {members} on the member list · {edited} you changed or added";
        if (select is not null)
            Selected = Rows.FirstOrDefault(r => r.Callsign == select);
    }

    private void RefreshRows()
    {
        Rows.Clear();
        foreach (var r in NetLog.AddressBook(_stations, FindText)) Rows.Add(r);
    }

    partial void OnFindTextChanged(string value) => RefreshRows();

    partial void OnSelectedChanged(NetRegular? value)
    {
        if (value is null) return;
        IsNewStation = false;
        EditCall = value.Callsign;
        EditName = value.Name;
        EditLocation = value.Location;
        EditCounty = value.County;
        EditState = value.State;
        EditNotes = value.Notes;
        EditInfo = Describe(value);
    }

    /// <summary>Where a station's details come from, in a line.</summary>
    public static string Describe(NetRegular r)
    {
        var parts = new List<string>();
        if (r.NetsAttended > 0)
            parts.Add($"{r.NetsAttended} net{(r.NetsAttended == 1 ? "" : "s")}" + (r.LastSeenUtc is DateTime d ? $", last {d:yyyy-MM-dd}" : ""));
        if (r.OnMemberList) parts.Add("on the member list");
        if (r.Edited) parts.Add("your changes are used");
        return parts.Count == 0 ? "" : string.Join(" · ", parts);
    }

    /// <summary>Clears the form so a station can be added by hand.</summary>
    [RelayCommand]
    private void NewStation()
    {
        Selected = null;
        IsNewStation = true;
        EditCall = EditName = EditLocation = EditCounty = EditState = EditNotes = "";
        EditInfo = "Type the station's callsign and details, then click Save (or press Enter). The form clears for the next station.";
    }

    /// <summary>Saves the form as this station's details; they fill in at its next check-in.</summary>
    [RelayCommand]
    private void Save()
    {
        if (_store is null) { Status = "The address book needs the Nets folder, which isn't available here."; return; }
        string call = NetLog.NormalizeCall(EditCall);
        if (!NetLog.LooksLikeCallsign(call))
        {
            Status = $"\"{EditCall}\" doesn't look like a callsign (letters and at least one digit, for example KE4CON).";
            return;
        }
        if (IsNewStation && _stations.ContainsKey(call))
        {
            Status = $"{call} is already in the address book; it has been picked so you can change it.";
            Reload(call);
            return;
        }
        var edit = new NetStationEdit(call, EditName.Trim(), EditLocation.Trim(), EditState.Trim().ToUpperInvariant(),
            EditCounty.Trim(), EditNotes.Trim(), DateTime.UtcNow);
        string? error = _store.SaveStationEdits(NetLog.UpsertEdit(_edits, edit));
        if (error is not null) { Status = error; return; }
        bool wasNew = IsNewStation;
        Reload(call);
        Changed?.Invoke(this, EventArgs.Empty);
        if (wasNew)
        {
            // Typing in a roster by hand: the form is cleared for the next station straight away.
            NewStation();
            Status = $"Saved {call}. Type the next station, or pick one from the list.";
            ReadyForNextStation?.Invoke(this, EventArgs.Empty);
            return;
        }
        Status = $"Saved {call}. These details fill in the next time {call} checks in.";
    }

    /// <summary>Drops your changes to the picked station, so its details come from past nets and the member list again.</summary>
    [RelayCommand]
    private void UndoChanges()
    {
        if (_store is null || Selected is null) { Status = "Pick a station first."; return; }
        string call = Selected.Callsign;
        if (!Selected.Edited) { Status = $"{call} has no changes of yours to undo."; return; }
        string? error = _store.SaveStationEdits(NetLog.RemoveEdit(_edits, call));
        if (error is not null) { Status = error; return; }
        Reload(call);
        Status = _stations.ContainsKey(call)
            ? $"Removed your changes to {call}; its details come from past nets and the member list again."
            : $"Removed {call}, which you had added by hand. Stations from past nets stay in Past nets.";
        if (Selected is null) NewStation();
        Changed?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>The address book as CSV (call, name, location, county, state, nets, last seen, notes).</summary>
    public string RenderCsv()
    {
        static string Q(string? v) => "\"" + (v ?? "").Replace("\"", "\"\"") + "\"";
        var lines = new List<string> { "Call,Name,Location,County,State,Nets,LastSeenUtc,MemberList,Changed,Notes" };
        foreach (var r in NetLog.AddressBook(_stations))
            lines.Add(string.Join(",", Q(r.Callsign), Q(r.Name), Q(r.Location), Q(r.County), Q(r.State),
                r.NetsAttended.ToString(System.Globalization.CultureInfo.InvariantCulture),
                r.LastSeenUtc is DateTime d ? d.ToString("yyyy-MM-dd HH:mm", System.Globalization.CultureInfo.InvariantCulture) : "",
                r.OnMemberList ? "yes" : "", r.Edited ? "yes" : "", Q(r.Notes)));
        return string.Join("\r\n", lines) + "\r\n";
    }

    public void ReportSaved(string path) => Status = $"Saved to {path}";
    public void ReportError(string message) => Status = message;

    /// <summary>Fills the window with made-up stations for the guide's picture (screenshot tool only).</summary>
    public void SeedDemo()
    {
        var t = new DateTime(2026, 12, 23, 1, 0, 0, DateTimeKind.Utc);
        _stations = new Dictionary<string, NetRegular>
        {
            ["KE4CON"] = new("KE4CON", "Jim", "Knoxville", "TN", "Knox", 14, t),
            ["W4ABC"] = new("W4ABC", "Ann", "Maryville", "TN", "Blount", 12, t, "EOC liaison; has a 2 m mobile", false, true),
            ["K4XYZ"] = new("K4XYZ", "Bob", "Sevierville", "TN", "Sevier", 9, t.AddDays(-7)),
            ["N4QRP"] = new("N4QRP", "Carol", "Oak Ridge", "TN", "Anderson", 6, t, "", true),
            ["KJ4DEF"] = new("KJ4DEF", "Dave", "Lenoir City", "TN", "Loudon", 3, t.AddDays(-14), "Prefers Dave, not David", true, true),
            ["WB4NEW"] = new("WB4NEW", "Erin", "Clinton", "TN", "Anderson", 0, null, "", true),
        };
        RefreshRows();
        Summary = "6 stations · 5 from past nets · 3 on the member list · 2 you changed or added";
        Selected = Rows.First(r => r.Callsign == "W4ABC");
        Status = "Saved W4ABC. These details fill in the next time W4ABC checks in.";
    }
}

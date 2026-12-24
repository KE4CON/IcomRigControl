using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using IcomRigControl.Services;

namespace IcomRigControl.UI.ViewModels;

/// <summary>
/// Loading a club roster file into the address book's member list. The file is read and shown
/// first: each column with its heading, a sample and what the program thinks it holds (matched
/// by its heading, in any order), plus the first stations as they would be saved. The NCO can
/// change what any column is, then choose to add to the member list or replace it. Nothing is
/// saved until Save is clicked; the address book's own corrections still win afterwards.
/// </summary>
public partial class StationBookViewModel
{
    /// The most stations the preview lists (the save uses every row).
    public const int PreviewRows = 8;

    private RosterTable? _roster;
    private string _rosterFileName = "";

    /// One row per column of the file being loaded.
    public ObservableCollection<RosterColumnItem> RosterColumns { get; } = new();

    /// The first stations as they would be saved with the columns as set now.
    public ObservableCollection<NetRegular> RosterPreview { get; } = new();

    [ObservableProperty] private bool _isImporting;
    [ObservableProperty] private bool _rosterReplace;
    [ObservableProperty] private string _rosterInfo = "";
    [ObservableProperty] private string _rosterProblem = "";

    /// The words the column pickers show, in order.
    public IReadOnlyList<string> RosterFieldLabels { get; } = NetRoster.Choices.Select(c => c.Label).ToList();

    /// <summary>Reads a roster file and shows how it was understood. Saves nothing.</summary>
    public void BeginImport(string text, string fileName)
    {
        var table = NetRoster.Read(text);
        if (table.Rows.Count == 0)
        {
            Status = $"{fileName} has no stations in it.";
            return;
        }
        _roster = table;
        _rosterFileName = fileName;
        RosterColumns.Clear();
        var guess = NetRoster.GuessFields(table);
        for (int i = 0; i < table.ColumnCount; i++)
        {
            string heading = table.HasHeadingRow && i < table.Headings.Count && table.Headings[i].Trim().Length > 0
                ? table.Headings[i].Trim() : $"Column {i + 1}";
            string sample = string.Join(" · ", table.Rows.Select(r => i < r.Count ? r[i].Trim() : "")
                .Where(v => v.Length > 0).Take(3));
            var item = new RosterColumnItem(heading, sample, Array.IndexOf(NetRoster.Choices.Select(c => c.Field).ToArray(), guess[i]));
            item.PropertyChanged += (_, _) => RefreshRosterPreview();
            RosterColumns.Add(item);
        }
        RosterReplace = false;
        IsImporting = true;
        RosterInfo = $"{fileName}: {table.Rows.Count} row{(table.Rows.Count == 1 ? "" : "s")}. " +
                     (table.HasHeadingRow
                         ? "Columns were matched by their headings. Check each one and change any that are wrong."
                         : "This file has no heading row, so it was read as Call, Name, Location, State, County, Notes. Change any column that is wrong.");
        RefreshRosterPreview();
        Status = "Nothing is saved until you click Save to the member list.";
    }

    private IReadOnlyList<RosterField> CurrentFields() =>
        RosterColumns.Select(c => NetRoster.Choices[Math.Clamp(c.FieldIndex, 0, NetRoster.Choices.Count - 1)].Field).ToList();

    private void RefreshRosterPreview()
    {
        RosterPreview.Clear();
        if (_roster is null) return;
        var fields = CurrentFields();
        if (NetRoster.CheckFields(fields) is string bad) { RosterProblem = bad; return; }
        var (members, problems) = NetRoster.Apply(_roster, fields);
        foreach (var m in members.Take(PreviewRows)) RosterPreview.Add(m);
        RosterProblem = $"{members.Count} station{(members.Count == 1 ? "" : "s")} will be saved" +
                        (members.Count > PreviewRows ? $" (the first {PreviewRows} are shown)" : "") + "." +
                        (problems.Count > 0 ? $" {problems.Count} line{(problems.Count == 1 ? " is" : "s are")} skipped: " +
                                              string.Join(" ", problems.Take(2)) + (problems.Count > 2 ? " …" : "") : "");
    }

    /// <summary>Saves the stations from the file into the member list: added to it, or replacing it.</summary>
    [RelayCommand]
    private void SaveRoster()
    {
        if (_roster is null) return;
        if (_store is null) { Status = "The address book needs the Nets folder, which isn't available here."; return; }
        var fields = CurrentFields();
        if (NetRoster.CheckFields(fields) is string bad) { Status = bad; return; }
        var (members, problems) = NetRoster.Apply(_roster, fields);
        if (members.Count == 0) { Status = "No callsigns were found with the columns as set. Check which column is Call."; return; }
        var (existing, loadError) = _store.LoadMembers();
        if (loadError is not null && !RosterReplace) { Status = loadError + " Nothing was saved."; return; }
        var merged = NetRoster.Merge(existing, members, RosterReplace);
        string? error = _store.SaveMembers(merged.Members);
        if (error is not null) { Status = error; return; }
        IsImporting = false;
        _roster = null;
        Reload();
        Status = (RosterReplace
                     ? $"Replaced the member list with {merged.Added} station{(merged.Added == 1 ? "" : "s")} from {_rosterFileName}."
                     : $"Added {merged.Added} new station{(merged.Added == 1 ? "" : "s")} from {_rosterFileName} and updated {merged.Updated} already on the list.") +
                 (problems.Count > 0 ? $" {problems.Count} line{(problems.Count == 1 ? " was" : "s were")} skipped." : "") +
                 " Your own changes in the address book still win.";
        Changed?.Invoke(this, EventArgs.Empty);
    }

    [RelayCommand]
    private void ChooseRosterAdd() => RosterReplace = false;

    [RelayCommand]
    private void ChooseRosterReplace() => RosterReplace = true;

    [RelayCommand]
    private void CancelRoster()
    {
        IsImporting = false;
        _roster = null;
        RosterColumns.Clear();
        RosterPreview.Clear();
        Status = "Nothing was loaded.";
    }

    /// The text of the blank roster file (headings only), for "Save a blank roster file…".
    public static string BlankRosterText() => NetRoster.TemplateHeadings + "\r\n";

    /// Fills the import panel for the guide's picture (screenshot tool only).
    public void SeedDemoImport() => BeginImport(
        "Callsign,First Name,Last Name,City,County,State,Email\n" +
        "KE4CON,Jim,,Knoxville,Knox,TN,\n" +
        "W4ABC,Ann,Baker,Maryville,Blount,TN,\n" +
        "K4XYZ,Bob,Young,Sevierville,Sevier,TN,\n" +
        "N4NEW,Fran,Lee,Clinton,Anderson,tn,\n",
        "club_roster.csv");
}

/// <summary>A column of the roster file being loaded: its heading, a few sample values, and what it is set to hold.</summary>
public partial class RosterColumnItem : ObservableObject
{
    public string Heading { get; }
    public string Sample { get; }

    /// The index into <see cref="NetRoster.Choices"/>.
    [ObservableProperty] private int _fieldIndex;

    public RosterColumnItem(string heading, string sample, int fieldIndex)
    {
        Heading = heading;
        Sample = sample.Length == 0 ? "(empty)" : sample;
        _fieldIndex = Math.Max(0, fieldIndex);
    }
}

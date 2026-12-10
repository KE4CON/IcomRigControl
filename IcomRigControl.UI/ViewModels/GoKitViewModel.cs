using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using IcomRigControl.RigModel;
using IcomRigControl.Services;

namespace IcomRigControl.UI.ViewModels;

/// <summary>
/// "Go-Kit Banks" window: named, portable sets of channels for a deployment ("County ARES",
/// "SKYWARN", "Field Day"). Pick a bank, and one-click Apply retunes the live VFO to a channel
/// (receive-only — nothing here keys the radio). A bank can be exported to a file and imported
/// on another machine or shared across a club. Consumes only RigModel + Services; the bank list
/// persists in AppSettings (load-then-modify).
/// </summary>
public partial class GoKitViewModel : ViewModelBase
{
    private readonly Transceiver _tx;
    private readonly SettingsService _settings;

    public ObservableCollection<GoKitBank> Banks { get; } = new();

    /// The channels of the currently selected bank (mirrors SelectedBank.Channels for the UI).
    public ObservableCollection<GoKitChannel> Channels { get; } = new();

    /// After an ICS 217A import, the per-resource lines that were NOT loaded (and why).
    public ObservableCollection<string> ImportReport { get; } = new();
    [ObservableProperty] private bool _hasImportReport;

    // DV (D-STAR) is IC-705-only; the HF-only 7300/MK2 don't offer it (capability-accurate UI).
    private static readonly string[] ModesWithDv =
        { "LSB", "USB", "CW", "CW-R", "RTTY", "RTTY-R", "AM", "FM", "DV" };
    private static readonly string[] ModesNoDv =
        { "LSB", "USB", "CW", "CW-R", "RTTY", "RTTY-R", "AM", "FM" };
    public IReadOnlyList<string> Modes => _tx.Model == RadioModel.IC705 ? ModesWithDv : ModesNoDv;

    [ObservableProperty] private GoKitBank? _selectedBank;
    [ObservableProperty] private string _selectedBankNotes = "";

    [ObservableProperty] private string _newBankName = "";

    // Add-channel form.
    [ObservableProperty] private string _newChannelName = "";
    [ObservableProperty] private string _newFrequency = "";
    [ObservableProperty] private string _newMode = "FM";
    [ObservableProperty] private string _newToneHz = "";
    [ObservableProperty] private string _newNote = "";

    [ObservableProperty] private string _status = "";

    public GoKitViewModel(Transceiver transceiver, SettingsService settings)
    {
        _tx = transceiver;
        _settings = settings;
        foreach (var b in _settings.Load().GoKitBanks) Banks.Add(b);
        SelectedBank = Banks.FirstOrDefault();
    }

    partial void OnSelectedBankChanged(GoKitBank? value)
    {
        Channels.Clear();
        if (value is not null)
            foreach (var c in value.Channels) Channels.Add(c);
        SelectedBankNotes = value?.Notes ?? "";
    }

    private void Persist()
    {
        var s = _settings.Load();                 // load-then-modify: keep every other setting
        s.GoKitBanks = Banks.ToList();
        _settings.Save(s);
    }

    [RelayCommand]
    private void AddBank()
    {
        string name = OperatingProfiles.MakeUniqueName(Banks.Select(b => b.Name),
            string.IsNullOrWhiteSpace(NewBankName) ? "New Bank" : NewBankName);
        var bank = new GoKitBank(name);
        Banks.Add(bank);
        Persist();
        SelectedBank = bank;
        NewBankName = "";
        Status = $"Added bank “{name}”.";
    }

    [RelayCommand]
    private void DeleteBank(GoKitBank? b)
    {
        if (b is null || !Banks.Contains(b)) return;
        Banks.Remove(b);
        if (ReferenceEquals(SelectedBank, b)) SelectedBank = Banks.FirstOrDefault();
        Persist();
        Status = $"Deleted bank “{b.Name}”.";
    }

    [RelayCommand]
    private void SaveNotes()
    {
        if (SelectedBank is null) return;
        int i = Banks.IndexOf(SelectedBank);
        if (i < 0) return;
        var updated = SelectedBank with { Notes = SelectedBankNotes?.Trim() ?? "" };
        updated.Channels = SelectedBank.Channels;     // keep the same channel list
        Banks[i] = updated;
        SelectedBank = updated;
        Persist();
        Status = "Bank notes saved.";
    }

    [RelayCommand]
    private void AddChannel()
    {
        if (SelectedBank is null)
        {
            Status = "Add or pick a bank first.";
            return;
        }
        long? hz = OperatingProfiles.ParseFrequencyHz(NewFrequency);
        if (hz is null or <= 0)
        {
            Status = "Enter a frequency, for example 146.520 (MHz) or 146.520.000.";
            return;
        }
        double? tone = null;
        if (!string.IsNullOrWhiteSpace(NewToneHz)
            && double.TryParse(NewToneHz.Trim(), System.Globalization.NumberStyles.Float,
                System.Globalization.CultureInfo.InvariantCulture, out double t) && t > 0)
            tone = t;

        string name = string.IsNullOrWhiteSpace(NewChannelName)
            ? OperatingProfiles.FormatFrequency(hz.Value)
            : NewChannelName.Trim();

        var ch = new GoKitChannel(name, hz.Value, NewMode, tone, NewNote?.Trim() ?? "");
        SelectedBank.Channels.Add(ch);
        Channels.Add(ch);
        Persist();
        NewChannelName = ""; NewFrequency = ""; NewToneHz = ""; NewNote = "";
        Status = $"Added “{name}” to “{SelectedBank.Name}”.";
    }

    [RelayCommand]
    private void DeleteChannel(GoKitChannel? c)
    {
        if (c is null || SelectedBank is null) return;
        SelectedBank.Channels.Remove(c);
        Channels.Remove(c);
        Persist();
        Status = $"Removed “{c.Name}”.";
    }

    /// <summary>Retunes the live radio to a channel (frequency + mode). Receive-only — never keys.</summary>
    [RelayCommand]
    private async Task Apply(GoKitChannel? c)
    {
        if (c is null) return;
        try
        {
            await _tx.SetFrequencyAsync(c.FrequencyHz);
            await _tx.SetModeAsync(c.Mode);
            string tone = c.ToneHz is > 0
                ? $" — set PL {c.ToneHz.Value.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture)} on the radio for this repeater"
                : "";
            Status = $"Tuned to “{c.Name}”: {GoKit.DescribeChannel(c)}{tone}";
        }
        catch (Exception ex)
        {
            Status = $"Could not tune to “{c.Name}”: {ex.Message}";
        }
    }

    // ---- Export / import (the window's handlers call these) ----

    public GoKitBank? CurrentBank => SelectedBank;
    public string RenderBankJson(GoKitBank b) => GoKit.ToJson(b);
    public string RenderBankText(GoKitBank b) => GoKit.ToText(b);
    public string RenderBankCsv(GoKitBank b) => GoKit.ToCsv(b);
    public string SuggestedBaseName(GoKitBank b)
    {
        var cleaned = new string((b.Name ?? "bank").Select(ch => char.IsLetterOrDigit(ch) ? ch : '_').ToArray());
        return $"gokit_{cleaned}";
    }

    /// <summary>Adds an imported bank (giving it a unique name), selects it, and persists.</summary>
    public void ImportBank(GoKitBank bank)
    {
        string name = OperatingProfiles.MakeUniqueName(Banks.Select(b => b.Name),
            string.IsNullOrWhiteSpace(bank.Name) ? "Imported Bank" : bank.Name);
        var added = new GoKitBank(name, bank.Notes ?? "") { Channels = bank.Channels ?? new List<GoKitChannel>() };
        Banks.Add(added);
        Persist();
        SelectedBank = added;
        Status = $"Imported “{name}” ({added.Channels.Count} channel(s)).";
    }

    public void ReportSaved(string path) => Status = $"Saved to {path}";
    public void ReportError(string message) => Status = message;

    // ---- ICS 217A (Communications Resource Availability Worksheet) ----
    // The bidirectional bridge: export the selected bank AS a 217A worksheet, or import a 217A
    // (the master incident radio-resource list) INTO a new bank, filtered to what THIS radio can
    // actually use so an incompatible resource (DMR / P25 / StarCom / trunked / out-of-band) is
    // never loaded into a radio that can't do it.

    public string RenderBank217AText(GoKitBank b) => Ics217A.ToText(BuildHeader(b), Ics217A.FromBank(b));
    public string RenderBank217ACsv(GoKitBank b) => Ics217A.ToCsv(BuildHeader(b), Ics217A.FromBank(b));

    public string Suggested217ABaseName(GoKitBank b)
    {
        var cleaned = new string((b.Name ?? "bank").Select(ch => char.IsLetterOrDigit(ch) ? ch : '_').ToArray());
        return $"ICS217A_{cleaned}";
    }

    private Ics217AHeader BuildHeader(GoKitBank b)
    {
        var s = _settings.Load();
        string call = new[] { s.MyCallsign, s.AprsCallsign, s.DxClusterLoginCall }
            .FirstOrDefault(c => !string.IsNullOrWhiteSpace(c))?.Trim() ?? "";
        // Incident name / operational period are incident metadata the operator completes on the
        // saved worksheet — we seed the incident with the bank name and leave the period blank.
        return new Ics217AHeader(b.Name ?? "", "", call, DateTime.UtcNow);
    }

    private RadioModel CurrentRadioModel()
    {
        var s = _settings.Load();
        return Enum.TryParse<RadioModel>(s.RadioModel, ignoreCase: true, out var rm) ? rm : RadioModel.IC7300;
    }

    /// <summary>
    /// Imports an ICS 217A worksheet (CSV, or best-effort fillable PDF) into a NEW go-kit bank,
    /// filtered to what the currently-selected radio can operate. The code-behind passes the file
    /// path; this never throws (problems come back as Status/report lines).
    /// </summary>
    public void ImportIcs217A(string path)
    {
        ImportReport.Clear();
        HasImportReport = false;

        var read = Ics217A.Import(path);
        if (!read.Any)
        {
            Status = read.Warnings.FirstOrDefault() ?? "No resources could be read from that file.";
            if (read.Warnings.Count > 0)
            {
                foreach (var w in read.Warnings) ImportReport.Add(w);
                HasImportReport = true;
            }
            return;
        }

        RadioModel model = CurrentRadioModel();
        string bankName = System.IO.Path.GetFileNameWithoutExtension(path);
        var result = Ics217A.ToBank(bankName, read.Resources, model);

        if (result.Bank.Channels.Count == 0)
        {
            Status = $"None of the {read.Resources.Count} resource(s) can be used by the {BandPlan.DisplayName(model)} — nothing imported. See the report.";
            foreach (var s2 in result.Skipped) ImportReport.Add(s2);
            HasImportReport = result.Skipped.Count > 0;
            return;
        }

        ImportBank(result.Bank);  // adds + selects + persists, with a unique name

        if (result.Skipped.Count > 0)
        {
            ImportReport.Add($"Not loaded ({result.Skipped.Count}) — not usable by the {BandPlan.DisplayName(model)}:");
            foreach (var s2 in result.Skipped) ImportReport.Add("  • " + s2);
            HasImportReport = true;
            Status = $"Imported {result.Bank.Channels.Count} channel(s); {result.Skipped.Count} skipped (see report).";
        }
        else
        {
            Status = $"Imported {result.Bank.Channels.Count} channel(s). Every resource was usable by the {BandPlan.DisplayName(model)}.";
        }
    }
}

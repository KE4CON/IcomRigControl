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
/// "Operating Profiles" window: named one-click freq/mode(/filter) setups the operator
/// recalls instantly. Applying a profile retunes the live VFO through the Transceiver (so
/// TransmitInhibited/SWR-guard are irrelevant — nothing here keys), and the list persists
/// in AppSettings (load-then-modify). Consumes only RigModel + Services.
/// </summary>
public partial class OperatingProfilesViewModel : ViewModelBase
{
    private readonly Transceiver _tx;
    private readonly SettingsService _settings;

    public ObservableCollection<OperatingProfile> Profiles { get; } = new();

    /// Radio modes the Transceiver understands (see StringToModeCode).
    // DV (D-STAR) is IC-705-only; the HF-only 7300/MK2 don't offer it (capability-accurate UI).
    private static readonly string[] ModesWithDv =
        { "LSB", "USB", "CW", "CW-R", "RTTY", "RTTY-R", "AM", "FM", "DV" };
    private static readonly string[] ModesNoDv =
        { "LSB", "USB", "CW", "CW-R", "RTTY", "RTTY-R", "AM", "FM" };
    public IReadOnlyList<string> Modes => _tx.Model == RadioModel.IC705 ? ModesWithDv : ModesNoDv;

    /// Filter choice for the add form: 0 = leave filter unchanged, else FIL1/2/3.
    public IReadOnlyList<int> Filters { get; } = new[] { 0, 1, 2, 3 };

    [ObservableProperty] private string _newName = "";
    [ObservableProperty] private string _newFrequency = "";
    [ObservableProperty] private string _newMode = "USB";
    [ObservableProperty] private int _newFilter;
    [ObservableProperty] private string _newNote = "";
    [ObservableProperty] private string _status = "";

    public OperatingProfilesViewModel(Transceiver transceiver, SettingsService settings)
    {
        _tx = transceiver;
        _settings = settings;
        foreach (var p in _settings.Load().OperatingProfiles) Profiles.Add(p);
    }

    private void Persist()
    {
        var s = _settings.Load();                 // load-then-modify: keep every other setting
        s.OperatingProfiles = Profiles.ToList();
        _settings.Save(s);
    }

    /// <summary>Applies the profile to the live radio (frequency, mode, and optional filter).</summary>
    [RelayCommand]
    private async Task Apply(OperatingProfile? p)
    {
        if (p is null) return;
        try
        {
            await _tx.SetFrequencyAsync(p.FrequencyHz);
            await _tx.SetModeAsync(p.Mode);
            if (p.FilterNumber is >= 1 and <= 3)
                await _tx.SetFilterAsync((byte)p.FilterNumber);
            Status = $"Applied “{p.Name}”: {OperatingProfiles.Describe(p)}";
        }
        catch (System.Exception ex)
        {
            Status = $"Could not apply “{p.Name}”: {ex.Message}";
        }
    }

    [RelayCommand]
    private void Delete(OperatingProfile? p)
    {
        if (p is null || !Profiles.Contains(p)) return;
        Profiles.Remove(p);
        Persist();
        Status = $"Deleted “{p.Name}”.";
    }

    /// <summary>Captures the radio's current frequency + mode as a new profile.</summary>
    [RelayCommand]
    private void SaveCurrent()
    {
        long hz = _tx.FrequencyHz;
        string mode = string.IsNullOrWhiteSpace(_tx.Mode) ? "USB" : _tx.Mode;
        if (hz <= 0)
        {
            Status = "No current frequency yet — connect to the radio first, then Save current.";
            return;
        }
        string name = Services.OperatingProfiles.MakeUniqueName(
            Profiles.Select(x => x.Name),
            string.IsNullOrWhiteSpace(NewName) ? $"{mode} {Services.OperatingProfiles.FormatFrequency(hz)}" : NewName);

        var profile = new OperatingProfile(name, hz, mode, 0, NewNote?.Trim() ?? "");
        Profiles.Add(profile);
        Persist();
        NewName = ""; NewNote = "";
        Status = $"Saved current as “{name}”: {Services.OperatingProfiles.Describe(profile)}";
    }

    /// <summary>Adds a profile from the typed form (name + frequency + mode + filter).</summary>
    [RelayCommand]
    private void AddManual()
    {
        long? hz = Services.OperatingProfiles.ParseFrequencyHz(NewFrequency);
        if (hz is null or <= 0)
        {
            Status = "Enter a frequency, for example 14.074 (MHz) or 14.074.000.";
            return;
        }
        string name = Services.OperatingProfiles.MakeUniqueName(
            Profiles.Select(x => x.Name),
            string.IsNullOrWhiteSpace(NewName) ? $"{NewMode} {Services.OperatingProfiles.FormatFrequency(hz.Value)}" : NewName);

        var profile = new OperatingProfile(name, hz.Value, NewMode, NewFilter, NewNote?.Trim() ?? "");
        Profiles.Add(profile);
        Persist();
        NewName = ""; NewFrequency = ""; NewNote = "";
        Status = $"Added “{name}”: {Services.OperatingProfiles.Describe(profile)}";
    }

    /// <summary>Adds the starter FT8 presets (skipping any whose name already exists).</summary>
    [RelayCommand]
    private void AddStarterPresets()
    {
        int added = 0;
        foreach (var p in Services.OperatingProfiles.StarterFt8Presets())
        {
            if (Profiles.Any(x => string.Equals(x.Name, p.Name, System.StringComparison.OrdinalIgnoreCase)))
                continue;
            Profiles.Add(p);
            added++;
        }
        if (added > 0) Persist();
        Status = added > 0 ? $"Added {added} starter FT8 preset(s)." : "Those starter presets are already in your list.";
    }
}

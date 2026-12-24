using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using IcomRigControl.RigModel;
using IcomRigControl.Services;

namespace IcomRigControl.UI.ViewModels;

/// <summary>
/// Saved nets (part 4 of net logging): nets the NCO runs again and again, kept with their
/// frequency, mode and filter and — on the IC-705 — their repeater duplex, offset and tone.
/// "Go to net" puts the radio there through <see cref="NetTuner"/>, which only tunes: nothing
/// here keys the transmitter. While a saved net is in use the window warns if the radio is
/// tuned away from it.
/// </summary>
public partial class NetControlViewModel
{
    // The saved net the radio was last sent to; the off-frequency warning compares against it.
    private NetSetup? _activeSetup;

    /// The saved nets, in the order they were saved (shared by every Net Control window).
    public ObservableCollection<NetSetupItem> SavedNets { get; } = new();

    [ObservableProperty] private NetSetupItem? _selectedSavedNet;

    // The "Save or change a saved net" form.
    [ObservableProperty] private string _setupName = "";
    [ObservableProperty] private string _setupFrequency = "";
    [ObservableProperty] private string _setupMode = "USB";
    [ObservableProperty] private int _setupFilterIndex;
    [ObservableProperty] private int _setupDuplexIndex;
    [ObservableProperty] private string _setupOffset = "0.600";
    [ObservableProperty] private int _setupToneModeIndex;
    [ObservableProperty] private double _setupToneHz = 100.0;
    [ObservableProperty] private string _setupSchedule = "";
    [ObservableProperty] private string _setupNote = "";
    [ObservableProperty] private string _setupScript = "";

    [ObservableProperty] private string _offFrequencyWarning = "";
    [ObservableProperty] private string _activeSetupInfo = "";

    /// The modes this radio has (DV on the IC-705 only).
    public IReadOnlyList<string> SetupModes => NetSetups.ModesFor(_tx.Model);

    /// Filter choices; the index is the filter number (0 = leave the radio's filter as it is).
    public IReadOnlyList<string> SetupFilters { get; } = new[] { "Leave as is", "FIL1", "FIL2", "FIL3" };

    /// Duplex choices; the index matches <see cref="DuplexMode"/>.
    public IReadOnlyList<string> SetupDuplexChoices { get; } = new[] { "Simplex", "DUP− (transmit below)", "DUP+ (transmit above)" };

    /// Tone choices; the index matches <see cref="NetToneMode"/>.
    public IReadOnlyList<string> SetupToneModes { get; } = new[] { "No tone", "TONE (send a tone)", "TSQL (tone squelch)" };

    public IReadOnlyList<double> SetupTones { get; } = NetSetups.StandardTones;

    /// Repeater settings exist on the IC-705 only (the IC-7300 and Mark II have no duplex).
    public bool ShowRepeaterSettings => NetSetups.SupportsRepeater(_tx.Model);

    public bool HasSavedNets => SavedNets.Count > 0;

    /// Loads the saved nets and starts watching the radio's frequency. Called from the constructor.
    private void InitSavedNets()
    {
        LoadSavedNets();
        _tx.FrequencyChanged += OnRadioFrequencyChanged;
        SetupFrequency = _tx.FrequencyHz > 0 ? FormatMhz(_tx.FrequencyHz) : "";
        SetupMode = SetupModes.Contains(_tx.Mode ?? "") ? _tx.Mode! : SetupModes[1];
    }

    /// Stops watching the radio (the window is closing).
    public void Detach() => _tx.FrequencyChanged -= OnRadioFrequencyChanged;

    private void LoadSavedNets(string? select = null)
    {
        SavedNets.Clear();
        if (_store is not null)
        {
            var (setups, error) = _store.LoadSetups();
            foreach (var s in setups) SavedNets.Add(new NetSetupItem(s));
            if (error is not null) Status = error;
        }
        SelectedSavedNet = select is null ? null
            : SavedNets.FirstOrDefault(i => string.Equals(i.Setup.Name, select, StringComparison.OrdinalIgnoreCase));
        OnPropertyChanged(nameof(HasSavedNets));
    }

    partial void OnSelectedSavedNetChanged(NetSetupItem? value)
    {
        if (value is null) return;
        var s = value.Setup;
        SetupName = s.Name;
        SetupFrequency = FormatMhz(s.FrequencyHz);
        SetupMode = s.Mode;
        SetupFilterIndex = Math.Clamp(s.FilterNumber, 0, 3);
        SetupDuplexIndex = (int)s.Duplex;
        SetupOffset = (s.OffsetHz / 1_000_000.0).ToString("0.000###", CultureInfo.InvariantCulture);
        SetupToneModeIndex = (int)s.ToneMode;
        SetupToneHz = NetSetups.IsStandardTone(s.ToneHz) ? NetSetups.StandardTones.First(t => Math.Abs(t - s.ToneHz) < 0.05) : 100.0;
        SetupSchedule = s.Schedule;
        SetupNote = s.Note;
        SetupScript = s.Script;
    }

    /// Fills the form's frequency and mode from what the radio is on now.
    [RelayCommand]
    private void UseRadioFrequency()
    {
        if (_tx.FrequencyHz <= 0) { Status = "The radio's frequency isn't known yet. Connect the radio first."; return; }
        SetupFrequency = FormatMhz(_tx.FrequencyHz);
        if (SetupModes.Contains(_tx.Mode ?? "")) SetupMode = _tx.Mode!;
        Status = $"Took {NetLog.FormatFrequency(_tx.FrequencyHz)} {_tx.Mode} from the radio.";
    }

    /// Builds a setup from the form, or returns the reason it can't (shown in Status).
    private NetSetup? SetupFromForm(out string? problem)
    {
        problem = null;
        var (min, max) = BandPlan.CoverageHz(_tx.Model);
        long? hz = FrequencyEntry.ParseToHz(SetupFrequency, min, max);
        if (hz is null)
        {
            problem = $"\"{SetupFrequency}\" isn't a frequency the {BandPlan.DisplayName(_tx.Model)} can tune. Type it in MHz, e.g. 3.940 or 146.940.";
            return null;
        }
        long offset = 0;
        if (ShowRepeaterSettings && SetupDuplexIndex != 0 && !FrequencyEntry.TryParseDuplexOffsetMhz(SetupOffset, out offset))
        {
            problem = $"\"{SetupOffset}\" isn't a repeater offset. Type it in MHz, e.g. 0.600 or 5.";
            return null;
        }
        var setup = new NetSetup(
            Name: string.IsNullOrWhiteSpace(SetupName) ? NetName.Trim() : SetupName.Trim(),
            FrequencyHz: hz.Value,
            Mode: SetupMode,
            FilterNumber: Math.Clamp(SetupFilterIndex, 0, 3),
            NetControlCall: NetControlCall.Trim().ToUpperInvariant(),
            Duplex: ShowRepeaterSettings ? (DuplexMode)Math.Clamp(SetupDuplexIndex, 0, 2) : DuplexMode.Simplex,
            OffsetHz: ShowRepeaterSettings && SetupDuplexIndex != 0 ? offset : 0,
            ToneMode: ShowRepeaterSettings ? (NetToneMode)Math.Clamp(SetupToneModeIndex, 0, 2) : NetToneMode.None,
            ToneHz: ShowRepeaterSettings && SetupToneModeIndex != 0 ? SetupToneHz : 0,
            Schedule: SetupSchedule.Trim(),
            Note: SetupNote.Trim(),
            Script: (SetupScript ?? "").Trim());
        var (errors, _) = NetSetups.Validate(setup, _tx.Model);
        if (errors.Count > 0) { problem = string.Join(" ", errors); return null; }
        return setup;
    }

    /// Saves the form as a saved net, replacing one with the same name. Never touches the radio.
    [RelayCommand]
    private void SaveSetup()
    {
        if (_store is null) { Status = "Saved nets need the Nets folder, which isn't available here."; return; }
        var setup = SetupFromForm(out string? problem);
        if (setup is null) { Status = problem ?? "The net could not be saved."; return; }

        var list = SavedNets.Select(i => i.Setup).ToList();
        int at = list.FindIndex(s => string.Equals(s.Name, setup.Name, StringComparison.OrdinalIgnoreCase));
        bool replaced = at >= 0;
        if (replaced) list[at] = setup; else list.Add(setup);
        string? error = _store.SaveSetups(list);
        if (error is not null) { Status = error; return; }
        LoadSavedNets(setup.Name);
        var (_, warnings) = NetSetups.Validate(setup, _tx.Model);
        Status = $"{(replaced ? "Updated" : "Saved")} the net \"{setup.Name}\". The radio was not changed."
                 + (warnings.Count > 0 ? " " + string.Join(" ", warnings) : "");
    }

    /// Removes the picked saved net (the nets you have run stay in Past nets).
    [RelayCommand]
    private void DeleteSetup()
    {
        if (_store is null || SelectedSavedNet is null) { Status = "Pick a saved net to delete first."; return; }
        string name = SelectedSavedNet.Setup.Name;
        var list = SavedNets.Select(i => i.Setup).Where(s => !ReferenceEquals(s, SelectedSavedNet.Setup)).ToList();
        string? error = _store.SaveSetups(list);
        if (error is not null) { Status = error; return; }
        LoadSavedNets();
        if (_activeSetup is not null && string.Equals(_activeSetup.Name, name, StringComparison.OrdinalIgnoreCase))
            SetActive(null);
        Status = $"Deleted the saved net \"{name}\". Past nets you ran under that name are kept.";
    }

    /// Puts the radio on the picked saved net — tune only, never transmit — and fills in the
    /// net's name and NCO call when no net is running yet.
    [RelayCommand]
    private async Task GoToNet()
    {
        if (SelectedSavedNet is null) { Status = "Pick a saved net first."; return; }
        var setup = SelectedSavedNet.Setup;
        var (ok, message) = await NetTuner.TuneAsync(_tx, setup);
        if (!ok) { Status = message; return; }

        if (CheckIns.Count == 0)
        {
            NetName = setup.Name;
            if (!string.IsNullOrWhiteSpace(setup.NetControlCall)) NetControlCall = setup.NetControlCall;
            _netFrequencyHz = setup.FrequencyHz;
        }
        else
        {
            message += " The net already running in this window keeps its name.";
        }
        SetActive(setup);
        Status = message;
    }

    private void SetActive(NetSetup? setup)
    {
        _activeSetup = setup;
        ActiveSetupInfo = setup is null ? "" : $"On the net: {setup.Name} · {NetSetups.Describe(setup)}";
        UpdateOffFrequency(_tx.FrequencyHz);
    }

    private void OnRadioFrequencyChanged(object? sender, long hz) =>
        Dispatcher.UIThread.Post(() => UpdateOffFrequency(hz));

    private void UpdateOffFrequency(long hz)
    {
        OffFrequencyWarning = _activeSetup is not null && NetSetups.IsOffFrequency(hz, _activeSetup.FrequencyHz)
            ? $"The radio is on {NetLog.FormatFrequency(hz)}, not the net's {NetLog.FormatFrequency(_activeSetup.FrequencyHz)}. Press Go to net to go back."
            : "";
    }

    /// The fill-ins a script can use, as one help line under the script box.
    public string ScriptFillInHelp { get; } = "Fill-ins: " + NetScript.FillInHelp();

    /// Puts the sample script in the box (only when it is empty, so nothing typed is lost).
    [RelayCommand]
    private void UseSampleScript()
    {
        if (!string.IsNullOrWhiteSpace(SetupScript)) { Status = "The script box already has words in it. Clear it first to use the sample."; return; }
        SetupScript = NetScript.Sample;
        Status = "Sample script added. Change it to suit your net, then save the net to keep it.";
    }

    /// <summary>
    /// The reading view for the net script: the script of the saved net in use (or picked),
    /// else the preamble and closing above. Null, with the reason in Status, when there is
    /// nothing to read. The reader only shows words; it never sends anything to the radio.
    /// </summary>
    public NetScriptReaderViewModel? CreateScriptReader()
    {
        var setup = CurrentSetupForScript();
        var steps = NetScript.StepsFor(setup?.Script, Preamble, Closing);
        if (steps.Count == 0)
        {
            Status = "There is no script to read yet. Type one in a saved net's Net script box, or in the preamble and closing.";
            return null;
        }
        string source = !string.IsNullOrWhiteSpace(setup?.Script) ? $"the saved net \"{setup!.Name}\"" : "the preamble and closing";
        Status = $"Reading the script from {source}.";
        return new NetScriptReaderViewModel(steps, ScriptValues, string.IsNullOrWhiteSpace(NetName) ? "Net script" : NetName.Trim());
    }

    // The saved net whose script is read: the one the radio was sent to, else the one picked.
    // Looked up again by name so a script edited and saved since Go to net is the one read.
    private NetSetup? CurrentSetupForScript()
    {
        string? name = _activeSetup?.Name ?? SelectedSavedNet?.Setup.Name;
        if (name is null) return null;
        return SavedNets.Select(i => i.Setup).FirstOrDefault(x => string.Equals(x.Name, name, StringComparison.OrdinalIgnoreCase))
               ?? _activeSetup;
    }

    private NetScriptValues ScriptValues() => new(
        NetName: NetName ?? "",
        NetControlCall: NetControlCall ?? "",
        FrequencyHz: _netFrequencyHz > 0 ? _netFrequencyHz : _tx.FrequencyHz,
        Mode: _activeSetup?.Mode ?? _tx.Mode ?? "",
        CheckInCount: CheckIns.Count,
        UtcNow: DateTime.UtcNow,
        LocalNow: DateTime.Now);

    private static string FormatMhz(long hz) => (hz / 1_000_000.0).ToString("0.000###", CultureInfo.InvariantCulture);

    /// Fills the saved-net part of the window for the guide's picture (screenshot tool only).
    private void SeedDemoSetups()
    {
        SavedNets.Clear();
        SavedNets.Add(new NetSetupItem(new NetSetup("Tuesday Night ARES Net", 3_923_000, "LSB", 0, "KE4CON",
            Schedule: "Tuesdays 2000 local", Script: NetScript.Sample)));
        SavedNets.Add(new NetSetupItem(new NetSetup("County ARES repeater net", 146_940_000, "FM", 0, "KE4CON",
            DuplexMode.Minus, 600_000, NetToneMode.Tone, 100.0, "Sundays 2100 local")));
        OnPropertyChanged(nameof(HasSavedNets));
        SelectedSavedNet = SavedNets[0];
        SetActive(SavedNets[0].Setup);
    }
}

/// <summary>A saved net as the picker shows it: its name and a one-line description.</summary>
public sealed record NetSetupItem(NetSetup Setup)
{
    public string Label => $"{Setup.Name} — {NetSetups.Describe(Setup)}";
}

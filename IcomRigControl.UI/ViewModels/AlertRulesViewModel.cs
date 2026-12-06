using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Linq;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using IcomRigControl.Services;

namespace IcomRigControl.UI.ViewModels;

/// <summary>
/// "Alerts" window: operator-defined meter watchers. Each rule watches one meter value
/// (SWR, supply voltage, S-meter, power, ALC, current) and, when it crosses a threshold,
/// notifies on-screen / phone / voice. READ-ONLY — nothing here keys or tunes the radio.
/// The list persists in AppSettings (load-then-modify) and is pushed live to the running
/// engine via <paramref name="applyRules"/>. A scrolling log shows alerts as they fire.
/// </summary>
public partial class AlertRulesViewModel : ViewModelBase
{
    private readonly SettingsService _settings;
    private readonly Action<IEnumerable<AlertRule>> _applyRules;

    public ObservableCollection<AlertRule> Rules { get; } = new();

    /// Most-recent-first log of alerts that have fired this session.
    public ObservableCollection<string> Log { get; } = new();

    public IReadOnlyList<AlertMetric> Metrics { get; } =
        Enum.GetValues<AlertMetric>();

    public IReadOnlyList<AlertOp> Ops { get; } =
        Enum.GetValues<AlertOp>();

    [ObservableProperty] private string _newName = "";
    [ObservableProperty] private AlertMetric _newMetric = AlertMetric.SwrRatio;
    [ObservableProperty] private AlertOp _newOp = AlertOp.AtOrAbove;
    [ObservableProperty] private string _newThreshold = "";
    [ObservableProperty] private string _newCooldown = "60";
    [ObservableProperty] private bool _newOnScreen = true;
    [ObservableProperty] private bool _newPush;
    [ObservableProperty] private bool _newSpeak;
    [ObservableProperty] private string _newMessage = "";
    [ObservableProperty] private string _status = "";

    public AlertRulesViewModel(SettingsService settings, Action<IEnumerable<AlertRule>> applyRules)
    {
        _settings = settings;
        _applyRules = applyRules;
        foreach (var r in _settings.Load().AlertRules) Rules.Add(r);
    }

    /// <summary>Call from the engine's Alerted event (on the UI thread) to log a fired alert.</summary>
    public void OnAlertFired(Alert a)
    {
        string line = $"{a.Time.ToLocalTime():HH:mm:ss}  {a.Text}";
        Log.Insert(0, line);
        while (Log.Count > 200) Log.RemoveAt(Log.Count - 1);
        Status = line;
    }

    private void Persist()
    {
        var s = _settings.Load();           // load-then-modify: keep every other setting
        s.AlertRules = Rules.ToList();
        _settings.Save(s);
        _applyRules(Rules);                 // push the new set to the running engine
    }

    [RelayCommand]
    private void AddManual()
    {
        if (!double.TryParse(NewThreshold?.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out double threshold))
        {
            Status = "Enter a threshold number, for example 2.0 (SWR) or 11.0 (volts).";
            return;
        }
        int cooldown = int.TryParse(NewCooldown?.Trim(), out int c) && c >= 0 ? c : 60;
        string name = string.IsNullOrWhiteSpace(NewName)
            ? AlertRules.MetricLabel(NewMetric)
            : NewName.Trim();

        var rule = new AlertRule(name, NewMetric, NewOp, threshold,
            Enabled: true, NotifyOnScreen: NewOnScreen, Push: NewPush, Speak: NewSpeak,
            CooldownSeconds: cooldown, Message: NewMessage?.Trim() ?? "");
        Rules.Add(rule);
        Persist();
        NewName = ""; NewThreshold = ""; NewMessage = "";
        Status = $"Added “{name}”: {AlertRules.Describe(rule)}";
    }

    [RelayCommand]
    private void Delete(AlertRule? r)
    {
        if (r is null || !Rules.Contains(r)) return;
        Rules.Remove(r);
        Persist();
        Status = $"Deleted “{r.Name}”.";
    }

    /// <summary>Flips a rule's Enabled flag (records are immutable, so replace in place).</summary>
    [RelayCommand]
    private void Toggle(AlertRule? r)
    {
        if (r is null) return;
        int i = Rules.IndexOf(r);
        if (i < 0) return;
        Rules[i] = r with { Enabled = !r.Enabled };
        Persist();
        Status = $"“{r.Name}” {(Rules[i].Enabled ? "enabled" : "disabled")}.";
    }

    [RelayCommand]
    private void AddStarters()
    {
        int added = 0;
        foreach (var r in AlertRules.StarterRules())
        {
            if (Rules.Any(x => string.Equals(x.Name, r.Name, StringComparison.OrdinalIgnoreCase)))
                continue;
            Rules.Add(r);
            added++;
        }
        if (added > 0) Persist();
        Status = added > 0 ? $"Added {added} starter rule(s)." : "Those starter rules are already in your list.";
    }
}

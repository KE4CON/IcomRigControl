using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using IcomRigControl.RigModel;

namespace IcomRigControl.UI.ViewModels;

/// A single radio level control (one CI-V command-14 sub-command) presented as a
/// slider in the front panel. The slider shows a friendly range (e.g. 0-100% or
/// 6-48 WPM); the radio speaks raw 0-255, so this maps between the two. Moving the
/// slider sends SetLevelAsync; a read-back (or a front-panel change) calls
/// SetFromRaw to update the slider without echoing a set back to the radio.
public partial class LevelControlViewModel : ObservableObject
{
    private readonly Transceiver _tx;
    private readonly double _min;
    private readonly double _max;
    private bool _suppress;
    private int _lastSentRaw = -1;

    public byte Sub { get; }
    public string Label { get; }
    public string Unit { get; }
    public double Minimum => _min;
    public double Maximum => _max;

    [ObservableProperty]
    private double _value;

    public LevelControlViewModel(Transceiver tx, byte sub, string label,
                                 double min, double max, string unit = "")
    {
        _tx = tx;
        Sub = sub;
        Label = label;
        _min = min;
        _max = max;
        Unit = unit;
        // A center-zero knob (PBT, notch, APF peak) starts in the middle, the radio's own default,
        // rather than hard over to one side, until the radio's reading arrives.
        _value = min < 0 && max > 0 ? 0 : min;
    }

    /// Turns the value into words for the readout ("≈ 50 W", "center"); null = rounded value + unit.
    public Func<double, string>? Formatter { get; set; }

    /// A second, smaller line under the readout (e.g. the percent behind "≈ 50 W"); "" for none.
    public Func<double, string>? CaptionFormatter { get; set; }

    /// The readout next to the slider or under the knob.
    public string ValueText
    {
        get
        {
            if (Formatter is not null) return Formatter(Value);
            long v = (long)Math.Round(Value);
            return string.IsNullOrEmpty(Unit) ? v.ToString() : $"{v} {Unit}";
        }
    }

    /// The small second line under the knob ("" when none). While the switch this knob belongs to is
    /// off, it says so, because the knob then changes nothing you can hear.
    public string Caption =>
        !IsActive && InactiveText.Length > 0 ? InactiveText : CaptionFormatter?.Invoke(Value) ?? "";

    /// False while the switch this knob belongs to is off (NB level while NB is off, and so on).
    /// The knob still works, so it can be set ahead of time, but it is drawn dimmed.
    [ObservableProperty]
    private bool _isActive = true;

    /// What the caption says while <see cref="IsActive"/> is false, e.g. "NB is off".
    public string InactiveText { get; set; } = "";

    partial void OnIsActiveChanged(bool value) => OnPropertyChanged(nameof(Caption));

    /// Re-read the readout and caption, when something they depend on changed (the BK-IN delay's
    /// seconds depend on the CW speed).
    public void RefreshText()
    {
        OnPropertyChanged(nameof(ValueText));
        OnPropertyChanged(nameof(Caption));
    }

    partial void OnValueChanged(double value)
    {
        OnPropertyChanged(nameof(ValueText));
        OnPropertyChanged(nameof(Caption));
        if (_suppress) return;

        int raw = DisplayToRaw(value);
        if (raw == _lastSentRaw) return; // only send when the 0-255 value actually changes
        _lastSentRaw = raw;
        _ = _tx.SetLevelAsync(Sub, raw);
    }

    /// Update the slider from a radio reading (0-255) without sending a set back.
    public void SetFromRaw(int raw)
    {
        _lastSentRaw = raw;
        _suppress = true;
        Value = RawToDisplay(raw);
        _suppress = false;
    }

    private int DisplayToRaw(double display)
    {
        double t = (display - _min) / (_max - _min);
        return Math.Clamp((int)Math.Round(t * 255.0), 0, 255);
    }

    private double RawToDisplay(int raw)
    {
        double t = Math.Clamp(raw, 0, 255) / 255.0;
        return _min + t * (_max - _min);
    }
}

/// A simple on/off radio function (a command-16 toggle, or the attenuator)
/// presented as a ToggleButton. The actual "send" is injected so this class works
/// for both function toggles (SetFunctionAsync) and the attenuator (SetAttenuatorAsync).
public partial class ToggleControlViewModel : ObservableObject
{
    private readonly Func<bool, System.Threading.Tasks.Task> _setter;
    private bool _suppress;

    /// The command-16 sub-command this maps to, or null for the attenuator (which
    /// isn't a command-16 function). Used to route read-backs to the right toggle.
    public byte? Sub { get; }
    public string Label { get; }

    [ObservableProperty]
    private bool _isOn;

    public ToggleControlViewModel(string label, byte? sub, Func<bool, System.Threading.Tasks.Task> setter)
    {
        Label = label;
        Sub = sub;
        _setter = setter;
    }

    partial void OnIsOnChanged(bool value)
    {
        if (_suppress) return;
        _ = _setter(value);
    }

    public void SetFromValue(bool on)
    {
        _suppress = true;
        IsOn = on;
        _suppress = false;
    }
}

/// A CTCSS tone-frequency picker (command 1B 00 repeater / 1B 01 tone squelch). The
/// operator chooses from the standard 50-tone EIA/TIA-603 CTCSS set; choosing a tone sends
/// it. The list is the industry-standard CTCSS frequencies, not an invented one.
public partial class ToneFrequencyViewModel : ObservableObject
{
    private readonly Func<double, System.Threading.Tasks.Task> _setter;
    private bool _suppress;

    /// The standard CTCSS tone frequencies (Hz), EIA/TIA-603.
    public static readonly double[] StandardTones =
    {
        67.0, 69.3, 71.9, 74.4, 77.0, 79.7, 82.5, 85.4, 88.5, 91.5,
        94.8, 97.4, 100.0, 103.5, 107.2, 110.9, 114.8, 118.8, 123.0, 127.3,
        131.8, 136.5, 141.3, 146.2, 151.4, 156.7, 159.8, 162.2, 165.5, 167.9,
        171.3, 173.8, 177.3, 179.9, 183.5, 186.2, 189.9, 192.8, 196.6, 199.5,
        203.5, 206.5, 210.7, 218.1, 225.7, 229.1, 233.6, 241.8, 250.3, 254.1,
    };

    public string Label { get; }
    public IReadOnlyList<double> Tones => StandardTones;

    [ObservableProperty]
    private double _selectedTone = 88.5;   // the most common default

    public ToneFrequencyViewModel(string label, Func<double, System.Threading.Tasks.Task> setter)
    {
        Label = label;
        _setter = setter;
    }

    partial void OnSelectedToneChanged(double value)
    {
        if (_suppress) return;
        _ = _setter(value);
    }

    /// Update from a reading without echoing a set back.
    public void SetFromValue(double toneHz)
    {
        _suppress = true;
        SelectedTone = toneHz;
        _suppress = false;
    }
}

/// A stepped radio function that cycles through a fixed set of values on click
/// (preamp OFF/AMP1/AMP2, AGC FAST/MID/SLOW). Shows the current label; clicking
/// advances to the next value and sends it.
public partial class SteppedControlViewModel : ObservableObject
{
    private readonly Func<byte, System.Threading.Tasks.Task> _setter;
    private IReadOnlyList<(byte Value, string Label)> _steps;
    private int _index;

    public byte Sub { get; }
    public string Name { get; }

    [ObservableProperty]
    private string _display;

    /// The most choices shown side by side as buttons; a control with more stays one cycling button.
    public const int MaxSideBySide = 4;

    /// Every choice as its own button, the current one lit (used when there are few choices, so all
    /// of them can be seen at once, like the radio's own OFF / AMP1 / AMP2 keys).
    public ObservableCollection<StepOption> Options { get; } = new();

    /// True when the choices are shown side by side; false for one button that steps through them.
    public bool ShowsOptions => _steps.Count <= MaxSideBySide;

    public SteppedControlViewModel(string name, byte sub,
                                   IReadOnlyList<(byte Value, string Label)> steps,
                                   Func<byte, System.Threading.Tasks.Task> setter)
    {
        Name = name;
        Sub = sub;
        _steps = steps;
        _setter = setter;
        _display = $"{name}: {steps[0].Label}";
        for (int i = 0; i < steps.Count; i++) Options.Add(new StepOption(this, i, steps[i].Label));
        MarkActive();
    }

    [RelayCommand]
    private void Cycle() => Select((_index + 1) % _steps.Count);

    /// Choose one of the steps (a click on its button) and send it.
    public void Select(int index)
    {
        if (index < 0 || index >= _steps.Count) return;
        _index = index;
        var (value, label) = _steps[_index];
        Display = $"{Name}: {label}";
        MarkActive();
        _ = _setter(value);
    }

    private void MarkActive()
    {
        for (int i = 0; i < Options.Count; i++) Options[i].IsActive = i == _index;
    }

    /// Update from a radio reading without advancing/sending.
    /// Replace the step labels (same values, same order) — e.g. the AGC time constant, whose
    /// seconds differ between AM and the other modes. Keeps the current step.
    public void Relabel(Func<byte, string> label)
    {
        var steps = new (byte Value, string Label)[_steps.Count];
        for (int i = 0; i < steps.Length; i++) steps[i] = (_steps[i].Value, label(_steps[i].Value));
        _steps = steps;
        Display = $"{Name}: {_steps[_index].Label}";
        for (int i = 0; i < Options.Count && i < steps.Length; i++) Options[i].Label = steps[i].Label;
    }

    public void SetFromValue(byte value)
    {
        for (int i = 0; i < _steps.Count; i++)
        {
            if (_steps[i].Value == value)
            {
                _index = i;
                Display = $"{Name}: {_steps[i].Label}";
                MarkActive();
                return;
            }
        }
    }
}

/// One choice of a <see cref="SteppedControlViewModel"/>, as its own button.
public partial class StepOption : ObservableObject
{
    private readonly SteppedControlViewModel _owner;
    private readonly int _index;

    [ObservableProperty]
    private string _label;

    /// Lit: the radio is on this choice now.
    [ObservableProperty]
    private bool _isActive;

    public StepOption(SteppedControlViewModel owner, int index, string label)
    {
        _owner = owner;
        _index = index;
        _label = label;
    }

    [RelayCommand]
    private void Choose() => _owner.Select(_index);
}

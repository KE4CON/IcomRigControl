using System;
using System.Collections.Generic;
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
        _value = min;
    }

    /// Rounded value + unit for the little readout next to the slider.
    public string ValueText
    {
        get
        {
            long v = (long)Math.Round(Value);
            return string.IsNullOrEmpty(Unit) ? v.ToString() : $"{v} {Unit}";
        }
    }

    partial void OnValueChanged(double value)
    {
        OnPropertyChanged(nameof(ValueText));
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

    public SteppedControlViewModel(string name, byte sub,
                                   IReadOnlyList<(byte Value, string Label)> steps,
                                   Func<byte, System.Threading.Tasks.Task> setter)
    {
        Name = name;
        Sub = sub;
        _steps = steps;
        _setter = setter;
        _display = $"{name}: {steps[0].Label}";
    }

    [RelayCommand]
    private void Cycle()
    {
        _index = (_index + 1) % _steps.Count;
        var (value, label) = _steps[_index];
        Display = $"{Name}: {label}";
        _ = _setter(value);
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
    }

    public void SetFromValue(byte value)
    {
        for (int i = 0; i < _steps.Count; i++)
        {
            if (_steps[i].Value == value)
            {
                _index = i;
                Display = $"{Name}: {_steps[i].Label}";
                return;
            }
        }
    }
}

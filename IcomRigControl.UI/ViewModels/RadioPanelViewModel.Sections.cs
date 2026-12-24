using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using IcomRigControl.CivEngine;
using IcomRigControl.RigModel;
using IcomRigControl.Services;

namespace IcomRigControl.UI.ViewModels;

/// <summary>
/// The Console layout's knobs and switches, sorted into sections by what they do (Receiver, Receive
/// filter, Noise, Transmit, CW, FM &amp; tones, Radio), each shown with its own picture or meter
/// (Jim, 2026-12-24). The controls are the SAME view-models the Classic drawer shows, so both layouts
/// stay in step; only the grouping is new. <see cref="ControlSections"/> (Services) says which control
/// goes where. This file also gives the knobs readouts that mean something (watts, seconds, "center").
/// </summary>
public partial class RadioPanelViewModel
{
    public ControlSection ReceiverSection { get; } = new("RECEIVER", "volume, gain and squelch");
    public ControlSection FilterSection { get; } = new("RECEIVE FILTER", "what you hear, and how wide");
    public ControlSection NoiseSection { get; } = new("NOISE", "blanker, noise reduction, auto notch");
    public ControlSection TransmitSection { get; } = new("TRANSMIT", "power, microphone, processor");
    public ControlSection CwSection { get; } = new("CW", "shown in CW mode");
    public ControlSection FmSection { get; } = new("FM & TONES", "shown in FM and DV");
    public ControlSection RadioSection { get; } = new("RADIO", "settings you rarely touch");

    /// Length of the power-out bar in the Transmit section (0..1).
    [ObservableProperty] private double _poFraction;
    /// Power out, e.g. "48 W".
    [ObservableProperty] private string _poText = "—";
    /// Length of the ALC bar in the Transmit section (0..1).
    [ObservableProperty] private double _alcFraction;
    /// ALC reading, e.g. "35 %".
    [ObservableProperty] private string _alcText = "—";

    /// The words under the filter picture, e.g. "2.4 kHz wide", or a note when the mode has no width.
    [ObservableProperty] private string _passbandCaption = "";

    private void InitSections()
    {
        var sections = new System.Collections.Generic.Dictionary<string, ControlSection>
        {
            [ControlSections.Receiver] = ReceiverSection,
            [ControlSections.Filter] = FilterSection,
            [ControlSections.Noise] = NoiseSection,
            [ControlSections.Transmit] = TransmitSection,
            [ControlSections.Cw] = CwSection,
            [ControlSections.Fm] = FmSection,
            [ControlSections.Radio] = RadioSection,
        };
        foreach (var k in RxLevels.Concat(TxLevels)) sections[ControlSections.For(k.Label)].Knobs.Add(k);
        foreach (var t in FunctionToggles) sections[ControlSections.For(t.Label)].Switches.Add(t);
        foreach (var c in SteppedControls) sections[ControlSections.For(c.Name)].Choices.Add(c);

        // Readouts in words.
        int rated = MeterBars.RatedPowerWatts(_radioModel);
        SetFormat(CivCommands.RfPower, v => ControlReadouts.PowerWatts(v, rated), v => $"{System.Math.Round(v)} % of {rated} W");
        SetFormat(CivCommands.PbtInner, ControlReadouts.CenteredPosition, null);
        SetFormat(CivCommands.PbtOuter, ControlReadouts.CenteredPosition, null);
        SetFormat(CivCommands.NotchPosition, ControlReadouts.CenteredPosition, null);
        SetFormat(CivCommands.CompLevel, v => $"{System.Math.Round(v)} of 10", null);
        SetFormat(CivCommands.BreakInDelay, v => $"{v:0.0} dots",
            v => ControlReadouts.BreakInSeconds(v, Knob(CivCommands.CwSpeed)?.Value ?? 0));
        if (Knob(CivCommands.CwSpeed) is { } speed)
            speed.PropertyChanged += (_, e) =>
            {
                if (e.PropertyName == nameof(LevelControlViewModel.Value)) Knob(CivCommands.BreakInDelay)?.RefreshText();
            };

        // A level knob that only acts while its switch is on is drawn dimmed, and says so, while it is off.
        Link("NB", CivCommands.NbLevel);
        Link("NR", CivCommands.NrLevel);
        Link("Notch", CivCommands.NotchPosition);
        Link("COMP", CivCommands.CompLevel);
        Link("MONI", CivCommands.MonitorLevel);
        Link("VOX", CivCommands.VoxGain);
        Link("VOX", CivCommands.AntiVoxGain);

        UpdateSectionVisibility();
        UpdatePassbandCaption();
        PropertyChanged += OnSectionsPropertyChanged;

        _transceiver.MeterUpdated += (_, s) =>
            Dispatcher.UIThread.Post(() =>
            {
                PoFraction = MeterBars.Power(s.RfPowerPercent);
                PoText = $"{s.RfPowerPercent * rated / 100.0:0.#} W";
                AlcFraction = MeterBars.Alc(s.AlcLevel);
                AlcText = $"{s.AlcLevel:0} %";
            });
    }

    private void OnSectionsPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(Mode))
        {
            UpdateSectionVisibility();
            UpdatePassbandCaption();
        }
        else if (e.PropertyName is nameof(SelectedFilterWidth) or nameof(FilterWidthAvailable))
        {
            UpdatePassband();
            UpdatePassbandCaption();
        }
    }

    private void UpdateSectionVisibility()
    {
        CwSection.IsShown = ControlSections.ShowsCw(Mode) && CwSection.HasControls;
        FmSection.IsShown = ControlSections.ShowsFm(Mode) && FmSection.HasControls;
        foreach (var s in new[] { ReceiverSection, FilterSection, NoiseSection, TransmitSection, RadioSection })
            s.IsShown = s.HasControls;
    }

    private void UpdatePassbandCaption()
    {
        if (!FilterWidthAvailable) { PassbandCaption = "This mode has no filter width setting"; return; }
        if (CurrentWidthHz() is not int hz) { PassbandCaption = "Width not read yet"; return; }
        // With the twin PBT moved apart, say roughly what really gets through (ControlReadouts, approximate).
        var levels = _transceiver.Levels;
        double pbt1 = levels.TryGetValue(CivCommands.PbtInner, out var p1) ? Bipolar(p1) : 0;
        double pbt2 = levels.TryGetValue(CivCommands.PbtOuter, out var p2) ? Bipolar(p2) : 0;
        PassbandCaption = ControlReadouts.PassbandCaption(hz, pbt1, pbt2);
    }

    /// The filter width in Hz as the panel last knew it (from the radio or the operator), or null.
    private int? CurrentWidthHz()
    {
        if (SelectedFilterWidth is null) return null;
        int i = FilterWidthChoices.IndexOf(SelectedFilterWidth);
        var steps = FilterWidth.Steps(_filterWidthKind);
        return i >= 0 && i < steps.Length ? steps[i] : null;
    }

    private LevelControlViewModel? Knob(byte sub) => _levelBySub.TryGetValue(sub, out var k) ? k : null;

    private void SetFormat(byte sub, System.Func<double, string> value, System.Func<double, string>? caption)
    {
        if (Knob(sub) is not { } k) return;
        k.Formatter = value;
        k.CaptionFormatter = caption;
        k.RefreshText();
    }

    private void Link(string switchLabel, byte levelSub)
    {
        var sw = FunctionToggles.FirstOrDefault(t => t.Label == switchLabel);
        if (sw is null || Knob(levelSub) is not { } k) return;
        k.InactiveText = $"{switchLabel} is off";
        k.IsActive = sw.IsOn;
        sw.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(ToggleControlViewModel.IsOn)) k.IsActive = sw.IsOn;
        };
    }

    /// Put both PBT knobs back to the middle (the filter as set, not shifted).
    [RelayCommand]
    private void CenterPbt()
    {
        if (Knob(CivCommands.PbtInner) is { } p1) p1.Value = 0;
        if (Knob(CivCommands.PbtOuter) is { } p2) p2.Value = 0;
    }
}

/// <summary>One section of the Console's knobs and switches: its title, and the knobs, switches and
/// multi-choice controls in it.</summary>
public partial class ControlSection : ObservableObject
{
    public ControlSection(string title, string hint)
    {
        Title = title;
        Hint = hint;
    }

    public string Title { get; }
    public string Hint { get; }
    public ObservableCollection<LevelControlViewModel> Knobs { get; } = new();
    public ObservableCollection<ToggleControlViewModel> Switches { get; } = new();
    public ObservableCollection<SteppedControlViewModel> Choices { get; } = new();

    public bool HasControls => Knobs.Count + Switches.Count + Choices.Count > 0;

    /// False while the section is folded away (CW outside CW modes, FM &amp; tones outside FM and DV).
    [ObservableProperty] private bool _isShown = true;
}

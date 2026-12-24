using System;
using System.Collections.Generic;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using IcomRigControl.Services;

namespace IcomRigControl.UI.ViewModels;

/// <summary>
/// The net script's reading view: one step at a time in large print, with Back and Next, and
/// the fill-ins ({NET}, {UTC} …) filled in again each time a step is shown so the times are
/// current. Words for the NCO to read aloud only: nothing here talks to the radio.
/// </summary>
public partial class NetScriptReaderViewModel : ViewModelBase
{
    /// Text sizes the A− / A+ buttons step through (points).
    public const double SmallestText = 16, LargestText = 48, TextStep = 4, StartText = 26;

    private readonly IReadOnlyList<string> _steps;
    private readonly Func<NetScriptValues> _values;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(StepLabel), nameof(CanGoBack), nameof(CanGoNext), nameof(NextLabel))]
    [NotifyCanExecuteChangedFor(nameof(BackCommand), nameof(NextCommand))]
    private int _index;

    [ObservableProperty] private string _stepText = "";
    [ObservableProperty] private double _textSize = StartText;

    public string Title { get; }

    public int StepCount => _steps.Count;
    public string StepLabel => $"Step {Index + 1} of {_steps.Count}";
    public bool CanGoBack => Index > 0;
    public bool CanGoNext => Index < _steps.Count - 1;
    public string NextLabel => CanGoNext ? "Next ▶" : "End of script";

    public NetScriptReaderViewModel(IReadOnlyList<string> steps, Func<NetScriptValues> values, string title)
    {
        if (steps.Count == 0) throw new ArgumentException("A script needs at least one step.", nameof(steps));
        _steps = steps;
        _values = values;
        Title = title;
        Refresh();
    }

    partial void OnIndexChanged(int value) => Refresh();

    /// Fills in the current step again (the window calls this now and then so the clock stays right).
    public void Refresh() => StepText = NetScript.Fill(_steps[Index], _values());

    [RelayCommand(CanExecute = nameof(CanGoNext))]
    private void Next() => Index++;

    [RelayCommand(CanExecute = nameof(CanGoBack))]
    private void Back() => Index--;

    [RelayCommand]
    private void StartOver() => Index = 0;

    [RelayCommand]
    private void Bigger() => TextSize = Math.Min(LargestText, TextSize + TextStep);

    [RelayCommand]
    private void Smaller() => TextSize = Math.Max(SmallestText, TextSize - TextStep);
}

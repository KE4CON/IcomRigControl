using System;
using System.Collections.ObjectModel;
using System.Threading.Tasks;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using IcomRigControl.CivEngine;
using IcomRigControl.RigModel;

namespace IcomRigControl.UI.ViewModels;

/// <summary>
/// The width of the selected IF filter (command 1A 03), shown in both layouts: a list of the widths the
/// current mode offers plus narrower / wider buttons. FM, WFM and DV have no width, so the control is
/// disabled there. Added 2026-12-21 at Jim's request (the radio's own FIL width, settable from the program).
/// </summary>
public partial class RadioPanelViewModel
{
    /// The widths the current mode offers, as labels ("50 Hz" … "3.6 kHz").
    public ObservableCollection<string> FilterWidthChoices { get; } = new();

    /// The selected filter's width as a label, or null when not known.
    [ObservableProperty]
    private string? _selectedFilterWidth;

    /// Whether the current mode has a width at all (not in FM, WFM or DV).
    [ObservableProperty]
    private bool _filterWidthAvailable;

    private FilterWidthKind _filterWidthKind = FilterWidthKind.None;
    private bool _applyingFilterWidthFromRadio;

    private void InitFilterWidth()
    {
        RebuildFilterWidthChoices(_transceiver.Mode);
        _transceiver.FilterWidthChanged += (_, hz) =>
            Dispatcher.UIThread.Post(() => ShowFilterWidthFromRadio(hz));
        _transceiver.ModeChanged += (_, mode) =>
            Dispatcher.UIThread.Post(() =>
            {
                // Each mode has its own width (and SSB, RTTY and AM their own tables), so read it
                // again only when the mode really changed, not on every repeated mode reply.
                if (_lastWidthMode == mode) return;
                _lastWidthMode = mode;
                RebuildFilterWidthChoices(mode);
                _ = ReadFilterWidthSafeAsync();
            });
    }

    private string? _lastWidthMode;

    private void RebuildFilterWidthChoices(string? mode)
    {
        _filterWidthKind = Transceiver.FilterWidthKindFor(mode);
        _applyingFilterWidthFromRadio = true;
        try
        {
            FilterWidthChoices.Clear();
            foreach (var hz in FilterWidth.Steps(_filterWidthKind)) FilterWidthChoices.Add(FilterWidth.Label(hz));
            SelectedFilterWidth = null;
        }
        finally { _applyingFilterWidthFromRadio = false; }
        FilterWidthAvailable = _filterWidthKind != FilterWidthKind.None;
        NarrowFilterWidthCommand.NotifyCanExecuteChanged();
        WidenFilterWidthCommand.NotifyCanExecuteChanged();
    }

    private void ShowFilterWidthFromRadio(int hz)
    {
        if (_filterWidthKind == FilterWidthKind.None || hz <= 0) return;
        _applyingFilterWidthFromRadio = true;
        try { SelectedFilterWidth = FilterWidth.Label(hz); }
        finally { _applyingFilterWidthFromRadio = false; }
        NarrowFilterWidthCommand.NotifyCanExecuteChanged();
        WidenFilterWidthCommand.NotifyCanExecuteChanged();
    }

    partial void OnSelectedFilterWidthChanged(string? value)
    {
        if (_applyingFilterWidthFromRadio || value is null) return;
        int index = FilterWidthChoices.IndexOf(value);
        if (index < 0) return;
        _ = SetFilterWidthSafeAsync(FilterWidth.IndexToHz(index, _filterWidthKind));
    }

    private int SelectedFilterWidthIndex =>
        SelectedFilterWidth is null ? -1 : FilterWidthChoices.IndexOf(SelectedFilterWidth);

    private bool CanNarrowFilterWidth() => FilterWidthAvailable && SelectedFilterWidthIndex > 0;
    private bool CanWidenFilterWidth() =>
        FilterWidthAvailable && SelectedFilterWidthIndex >= 0 && SelectedFilterWidthIndex < FilterWidthChoices.Count - 1;

    /// One step narrower (the next width down in the mode's table).
    [RelayCommand(CanExecute = nameof(CanNarrowFilterWidth))]
    private void NarrowFilterWidth() => StepFilterWidth(-1);

    /// One step wider.
    [RelayCommand(CanExecute = nameof(CanWidenFilterWidth))]
    private void WidenFilterWidth() => StepFilterWidth(+1);

    private void StepFilterWidth(int delta)
    {
        int index = SelectedFilterWidthIndex;
        if (index < 0) return;
        index = Math.Clamp(index + delta, 0, FilterWidthChoices.Count - 1);
        SelectedFilterWidth = FilterWidthChoices[index]; // sends it through OnSelectedFilterWidthChanged
        NarrowFilterWidthCommand.NotifyCanExecuteChanged();
        WidenFilterWidthCommand.NotifyCanExecuteChanged();
    }

    private async Task SetFilterWidthSafeAsync(int hz)
    {
        try { await _transceiver.SetFilterWidthAsync(hz); }
        catch (Exception ex) { StatusMessage = $"Couldn't set the filter width: {ex.Message}"; }
    }

    private async Task ReadFilterWidthSafeAsync()
    {
        try { await _transceiver.ReadFilterWidthAsync(); }
        catch (Exception ex) { StatusMessage = $"Couldn't read the filter width: {ex.Message}"; }
    }
}

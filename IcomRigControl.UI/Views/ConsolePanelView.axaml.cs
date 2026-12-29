using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Threading;
using IcomRigControl.Services;
using IcomRigControl.UI.ViewModels;

namespace IcomRigControl.UI.Views;

/// <summary>
/// The Console layout of one radio's panel (Settings > Appearance > Main window layout). Same
/// <see cref="RadioPanelViewModel"/> as the Classic <see cref="RadioPanelView"/>; this code-behind only
/// feeds the scope and turns scope clicks into tuning or markers, as the Classic one does. It listens
/// to the radio only while it is on screen, so switching layouts never leaves a hidden copy drawing.
/// </summary>
public partial class ConsolePanelView : UserControl
{
    private RadioPanelViewModel? _vm;

    public ConsolePanelView()
    {
        InitializeComponent();
        Scope.MarkerPlaced += OnScopeMarkerPlaced;
        Scope.FrequencyClicked += OnScopeFrequencyClicked;
        DataContextChanged += (_, _) => Rewire();
        ConsoleRoot.SizeChanged += (_, e) => ApplyControlHeights(e.NewSize.Height);
    }

    /// <summary>On a tall screen the control areas share the extra height with the waterfall (ConsoleLayoutHeights).</summary>
    private void ApplyControlHeights(double panelHeight)
    {
        var (knobs, more) = ConsoleLayoutHeights.For(panelHeight);
        KnobSectionsScroll.MaxHeight = knobs;
        MoreControlsScroll.MaxHeight = more;
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        Rewire();
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnDetachedFromVisualTree(e);
        Unhook();
    }

    private void Rewire()
    {
        Unhook();
        if (VisualRoot is null || DataContext is not RadioPanelViewModel vm) return;
        _vm = vm;
        _vm.Transceiver.WaveformUpdated += OnWaveform;
    }

    private void Unhook()
    {
        if (_vm is not null) _vm.Transceiver.WaveformUpdated -= OnWaveform;
        _vm = null;
    }

    private void OnWaveform(object? sender, int[] waveform) =>
        Dispatcher.UIThread.Post(() => Scope.PushSweep(waveform));

    private void OnScopeMarkerPlaced(object? sender, double fraction)
    {
        if (DataContext is not RadioPanelViewModel vm) return;
        long center = vm.Transceiver.FrequencyHz;
        long span = vm.Transceiver.CurrentSpanHz;
        int pixelX = (int)(fraction * 474);
        long freq = CivEngine.WaterfallFrequencyMapper.PixelToFrequency(pixelX, 475, center, span);
        Scope.AddMarker(fraction, CivEngine.WaterfallFrequencyMapper.FormatFrequencyLabel(freq));
    }

    private void OnScopeFrequencyClicked(object? sender, double fraction)
    {
        if (DataContext is not RadioPanelViewModel vm) return;
        fraction = Math.Clamp(fraction, 0.0, 1.0);
        if (vm.TuneToWaterfallPositionCommand.CanExecute(fraction))
            vm.TuneToWaterfallPositionCommand.Execute(fraction);
    }

    private void ResetPeak_Click(object? sender, Avalonia.Interactivity.RoutedEventArgs e) => Scope.ResetPeakHold();
    private void ClearMarkers_Click(object? sender, Avalonia.Interactivity.RoutedEventArgs e) => Scope.ClearMarkers();
}

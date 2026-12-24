using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using IcomRigControl.CivEngine;

namespace IcomRigControl.UI.ViewModels;

/// <summary>
/// Group 3 of "control every radio feature Icom documents": memory channels and scan from the
/// main window (the Classic drawer's MEMORY row and SCAN row; the Console's More controls). Write
/// and Clear change the radio's memory, so each needs a second click within a few seconds.
/// </summary>
public partial class RadioPanelViewModel
{
    /// One scan type the radio lists (command 0E sub-command) and its name.
    public sealed record ScanTypeOption(byte Sub, string Label);

    /// The scan types this radio has; the Scan button starts the selected one.
    public IReadOnlyList<ScanTypeOption> ScanTypeOptions { get; private set; } = Array.Empty<ScanTypeOption>();

    [ObservableProperty] private ScanTypeOption? _selectedScanType;

    /// Scan resume (0E D0 / D3) — the radio has no read for it, so it starts from what was last sent.
    public SteppedControlViewModel? ScanResumeControl { get; private set; }

    /// Which select channels a select memory scan covers (0E B2): ALL, SEL1, SEL2, SEL3.
    public SteppedControlViewModel? SelectScanGroupControl { get; private set; }

    /// Make the current memory channel a select channel (0E B0 / B1): none, SEL1, SEL2, SEL3.
    public SteppedControlViewModel? SelectChannelControl { get; private set; }

    /// The IC-705's memory groups (08 A0); the IC-7300 family's P1 / P2 edge channels (08 01).
    public bool ShowMemoryGroups => _transceiver.HasMemoryGroups;
    public bool ShowScanEdges => _transceiver.HasScanEdgeChannels;

    /// The memory channel number the operator typed (00-99 on the IC-705, 1-99 on the others).
    [ObservableProperty] private string _memoryChannelInput = "";

    /// The IC-705 memory group the operator typed (0-99, or 100 for the call channels).
    [ObservableProperty] private string _memoryGroupInput = "";

    /// The Write and Clear buttons' labels; each reads "Sure? Click again" while armed.
    [ObservableProperty] private string _writeMemoryLabel = "Write";
    [ObservableProperty] private string _clearMemoryLabel = "Clear";

    public string MemoryChannelHint => _transceiver.FirstMemoryChannel == 0 ? "00-99" : "1-99";

    private DateTime _writeArmedUntil, _clearArmedUntil;
    private static readonly TimeSpan ArmTime = TimeSpan.FromSeconds(4);

    private void BuildMemoryScan()
    {
        ScanTypeOptions = _transceiver.ScanTypes.Select(t => new ScanTypeOption(t, ScanTypeLabel(t))).ToArray();
        SelectedScanType = ScanTypeOptions.FirstOrDefault();

        ScanResumeControl = new SteppedControlViewModel("Resume", 0xFC,
            new (byte, string)[] { (0x01, "ON"), (0x00, "OFF") },
            v => _transceiver.SetScanResumeAsync(v == 0x01));
        SelectScanGroupControl = new SteppedControlViewModel("SEL scan", 0xFB,
            new (byte, string)[] { (0x00, "ALL"), (0x01, "SEL1"), (0x02, "SEL2"), (0x03, "SEL3") },
            v => _transceiver.SetSelectScanGroupAsync(v));
        SelectChannelControl = new SteppedControlViewModel("This ch", 0xFA,
            new (byte, string)[] { (0x00, "not SEL"), (0x01, "SEL1"), (0x02, "SEL2"), (0x03, "SEL3") },
            v => _transceiver.SetSelectChannelAsync(v));
    }

    /// The radio's own names for its scan types (the CI-V references' wording).
    private static string ScanTypeLabel(byte sub) => sub switch
    {
        CivCommands.ScanStart => "Programmed / memory",
        CivCommands.ScanProgrammed => "Programmed",
        CivCommands.ScanFineProgrammed => "Fine programmed",
        CivCommands.ScanDeltaF => "∂F",
        CivCommands.ScanFineDeltaF => "Fine ∂F",
        CivCommands.ScanMemory => "Memory",
        CivCommands.ScanSelectMemory => "Select memory",
        CivCommands.ScanModeSelect => "Mode select",
        _ => $"0E {sub:X2}",
    };

    /// The Scan button: a ∂F type first sets the span chosen in the ∂F box.
    private async Task StartSelectedScanTypeAsync()
    {
        byte sub = SelectedScanType?.Sub ?? CivCommands.ScanStart;
        if (sub is CivCommands.ScanDeltaF or CivCommands.ScanFineDeltaF)
            await _transceiver.SetDeltaFSpanAsync(SelectedScanSpan?.Index ?? 2);
        await _transceiver.StartScanTypeAsync(sub);
    }

    [RelayCommand]
    private async Task GoToMemory()
    {
        if (!IsConnected) return;
        if (!int.TryParse(MemoryChannelInput.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out int ch)
            || ch < _transceiver.FirstMemoryChannel || ch > 99)
        {
            StatusMessage = $"Type a memory channel number, {MemoryChannelHint}.";
            return;
        }
        await _transceiver.SelectMemoryAsync(ch);
        StatusMessage = $"Memory channel {ch:00}.";
    }

    [RelayCommand]
    private async Task GoToMemoryGroup()
    {
        if (!IsConnected) return;
        if (!int.TryParse(MemoryGroupInput.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out int g)
            || g < 0 || g > 100)
        {
            StatusMessage = "Type a memory group, 0-99 (100 = the call channels).";
            return;
        }
        await _transceiver.SelectMemoryGroupAsync(g);
        StatusMessage = g == 100 ? "Call channels." : $"Memory group {g:00}.";
    }

    [RelayCommand]
    private async Task GoToScanEdge(string? which)
    {
        if (!IsConnected) return;
        int p = which == "2" ? 2 : 1;
        await _transceiver.SelectScanEdgeAsync(p);
        StatusMessage = $"Scan edge channel P{p}.";
    }

    [RelayCommand]
    private async Task MemoryToVfo()
    {
        if (!IsConnected) return;
        await _transceiver.MemoryToVfoAsync();
        StatusMessage = "Memory channel copied to the VFO.";
    }

    /// First click arms; a second click within a few seconds stores into the selected channel.
    [RelayCommand]
    private async Task WriteMemory()
    {
        if (!IsConnected) return;
        if (DateTime.UtcNow > _writeArmedUntil)
        {
            _writeArmedUntil = DateTime.UtcNow + ArmTime;
            WriteMemoryLabel = "Sure? Click again";
            StatusMessage = "Write replaces what is in the selected memory channel. Click Write again to go ahead.";
            DisarmLater(() => WriteMemoryLabel = "Write");
            return;
        }
        _writeArmedUntil = DateTime.MinValue;
        WriteMemoryLabel = "Write";
        await _transceiver.WriteMemoryAsync();
        StatusMessage = "Stored in the selected memory channel.";
    }

    /// First click arms; a second click within a few seconds clears the selected channel.
    [RelayCommand]
    private async Task ClearMemory()
    {
        if (!IsConnected) return;
        if (DateTime.UtcNow > _clearArmedUntil)
        {
            _clearArmedUntil = DateTime.UtcNow + ArmTime;
            ClearMemoryLabel = "Sure? Click again";
            StatusMessage = "Clear empties the selected memory channel. Click Clear again to go ahead.";
            DisarmLater(() => ClearMemoryLabel = "Clear");
            return;
        }
        _clearArmedUntil = DateTime.MinValue;
        ClearMemoryLabel = "Clear";
        await _transceiver.ClearMemoryAsync();
        StatusMessage = "Selected memory channel cleared.";
    }

    private static void DisarmLater(Action reset) =>
        DispatcherTimer.RunOnce(reset, ArmTime);
}

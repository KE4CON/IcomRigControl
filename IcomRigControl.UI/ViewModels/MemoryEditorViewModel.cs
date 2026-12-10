using System;
using System.Collections.ObjectModel;
using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using IcomRigControl.RigModel;
using IcomRigControl.Services;

namespace IcomRigControl.UI.ViewModels;

public partial class MemoryEditorViewModel : ViewModelBase
{
    private readonly Transceiver _transceiver;
    private readonly (long MinHz, long MaxHz) _coverage;
    private readonly bool _supportsDv;   // IC-705 only — gates DV in the mode picker
    private CancellationTokenSource? _readCts;

    /// Editable rows (each wraps an immutable MemoryChannel for two-way binding).
    public ObservableCollection<MemoryChannelEditViewModel> Channels { get; } = new();

    [ObservableProperty]
    private bool _isBusy;

    [ObservableProperty]
    private string _progressText = "Ready";

    [ObservableProperty]
    private double _progressPercent;

    /// A multi-line report of the last ICS-205 import: how many channels were
    /// loaded, plus any warnings (unmapped tones, >99 channels, etc.). Empty
    /// until an import happens.
    [ObservableProperty]
    private string _importReport = string.Empty;

    public MemoryEditorViewModel(Transceiver transceiver)
    {
        _transceiver = transceiver;
        _coverage = BandPlan.CoverageHz(transceiver.Model);
        _supportsDv = transceiver.Model == RadioModel.IC705;
    }

    /// Imports an ICS-205 communications plan (CSV or fillable PDF, chosen by
    /// file extension) and appends the resulting channels to the list. Never
    /// throws — any problem is surfaced in the import report. The operator then
    /// uses "Write All Channels" to send each channel (RX frequency + mode, plus
    /// repeater PL tones and split/offset where the plan has them) to the radio.
    public void ImportIcs205(string filePath)
    {
        Ics205ImportResult result;
        try
        {
            result = Ics205Importer.Import(filePath);
        }
        catch (Exception ex)
        {
            ImportReport = $"Import failed: {ex.Message}";
            ProgressText = "Import failed.";
            return;
        }

        foreach (var ch in result.Channels)
            Channels.Add(MemoryChannelEditViewModel.FromModel(ch, _supportsDv));

        var sb = new StringBuilder();
        sb.AppendLine($"Imported {result.Channels.Count} channel(s) from {Path.GetFileName(filePath)}.");
        if (result.Channels.Count > 0)
            sb.AppendLine("You can edit any field in the grid before sending. \"Write All Channels\" " +
                          "sends each channel's RX frequency + mode, and — for channels that have them — " +
                          "the repeater PL tone(s) and the TX frequency as a split. Tone and split writing " +
                          "is new; confirm it on your radio against a known repeater channel before relying " +
                          "on it in the field.");
        foreach (var w in result.Warnings)
            sb.AppendLine("• " + w);
        ImportReport = sb.ToString().TrimEnd();

        ProgressText = result.Warnings.Count > 0
            ? $"Imported {result.Channels.Count} channel(s) — {result.Warnings.Count} note(s), see below."
            : $"Imported {result.Channels.Count} channel(s).";
    }

    [RelayCommand]
    private async Task ReadAllChannels()
    {
        if (IsBusy) return;

        IsBusy = true;
        Channels.Clear();
        _readCts = new CancellationTokenSource();

        var progress = new Progress<(int current, int total)>(p =>
        {
            Dispatcher.UIThread.Post(() =>
            {
                ProgressText = $"Reading channel {p.current} of {p.total}...";
                ProgressPercent = (double)p.current / p.total * 100;
            });
        });

        try
        {
            var results = await _transceiver.ReadAllMemoriesAsync(progress, _readCts.Token);

            await Dispatcher.UIThread.InvokeAsync(() =>
            {
                foreach (var ch in results)
                {
                    Channels.Add(MemoryChannelEditViewModel.FromModel(ch, _supportsDv));
                }
                ProgressText = $"Done — {results.Count} channels found. Edit any field, then Write All Channels.";
            });
        }
        catch (OperationCanceledException)
        {
            await Dispatcher.UIThread.InvokeAsync(() => ProgressText = "Read cancelled.");
        }
        catch (Exception ex)
        {
            await Dispatcher.UIThread.InvokeAsync(() => ProgressText = $"Error: {ex.Message}");
        }
        finally
        {
            await Dispatcher.UIThread.InvokeAsync(() =>
            {
                IsBusy = false;
                ProgressPercent = 0;
            });
        }
    }

    [RelayCommand]
    private void CancelRead()
    {
        _readCts?.Cancel();
    }

    [RelayCommand]
    private async Task WriteAllChannels()
    {
        if (IsBusy) return;

        // Parse every editable row FIRST, so a bad entry is reported instead of
        // silently half-writing. Blank placeholder rows are skipped; rows whose
        // frequency can't be read are collected as errors and not written.
        var toWrite = new System.Collections.Generic.List<MemoryChannel>();
        var errors = new System.Collections.Generic.List<string>();
        int skipped = 0;
        foreach (var row in Channels)
        {
            if (row.IsBlank) { skipped++; continue; }
            var model = row.ToModel(_coverage.MinHz, _coverage.MaxHz, out var error);
            if (model is null) errors.Add(error!);
            else toWrite.Add(model);
        }

        if (errors.Count > 0)
        {
            ImportReport = "Fix these before writing:\n" + string.Join("\n", errors.ConvertAll(e => "• " + e));
            ProgressText = $"Nothing written — {errors.Count} channel(s) need fixing (see below).";
            IsBusy = false;
            return;
        }

        int total = toWrite.Count;
        int done = 0;

        try
        {
            foreach (var ch in toWrite)
            {
                await _transceiver.WriteMemoryChannelAsync(ch);
                done++;
                int currentDone = done;
                await Dispatcher.UIThread.InvokeAsync(() =>
                {
                    ProgressText = $"Writing channel {currentDone} of {total}...";
                    ProgressPercent = total > 0 ? (double)currentDone / total * 100 : 0;
                });
            }
            await Dispatcher.UIThread.InvokeAsync(() => ProgressText =
                skipped > 0
                    ? $"Done — {total} channel(s) written ({skipped} blank row(s) skipped)."
                    : $"Done — {total} channel(s) written.");
        }
        catch (Exception ex)
        {
            await Dispatcher.UIThread.InvokeAsync(() => ProgressText = $"Error: {ex.Message}");
        }
        finally
        {
            await Dispatcher.UIThread.InvokeAsync(() =>
            {
                IsBusy = false;
                ProgressPercent = 0;
            });
        }
    }

    [RelayCommand]
    private void AddEmptyChannel()
    {
        int nextNumber = Channels.Count > 0 ? Channels[^1].ChannelNumber + 1 : 1;
        if (nextNumber <= 99)
        {
            Channels.Add(new MemoryChannelEditViewModel { SupportsDv = _supportsDv, ChannelNumber = nextNumber, Mode = "USB" });
            ProgressText = $"Added channel {nextNumber} — type its frequency, mode and name, then Write All Channels.";
        }
    }

    /// Remove one row from the editing list. This only drops it from the list on
    /// screen — it does not erase anything on the radio (nothing is sent until you
    /// Write All Channels).
    [RelayCommand]
    private void RemoveChannel(MemoryChannelEditViewModel? row)
    {
        if (row is not null)
            Channels.Remove(row);
    }
}
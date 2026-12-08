using System;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using IcomRigControl.Services;

namespace IcomRigControl.UI.ViewModels;

/// <summary>
/// Band DVR window: controls the app-wide BandRecorder (shared, so per-QSO audio and
/// monitoring survive closing this window) — instant replay of the last minute,
/// record-to-WAV, and a recordings manager (play, delete, total size) so the disk
/// doesn't fill up. See CLAUDE.md Band DVR.
/// </summary>
public partial class BandDvrViewModel : ViewModelBase, IDisposable
{
    private readonly SettingsService _settingsService;
    private readonly BandRecorder _recorder;
    private readonly ScopeRecorder _scopeRecorder;
    private readonly IAudioPlayer _player = AudioDevices.CreatePlayer();

    /// Raised when the user asks to replay the waterfall history — the view renders
    /// the frames into its waterfall control (kept in the view to stay MVVM-clean).
    public event Action<IReadOnlyList<int[]>>? WaterfallReplayRequested;

    /// Set by the window code-behind to pop an "are you absolutely sure?" dialog before
    /// an irreversible delete. Returns true only if the user confirms. When unset (e.g.
    /// a headless test), deletes proceed — the guard is a UI safety, not a lock.
    public Func<string, Task<bool>>? ConfirmDeleteAsync { get; set; }

    [ObservableProperty] private bool _isMonitoring;
    [ObservableProperty] private bool _isRecording;
    [ObservableProperty] private string _totalSize = "";
    [ObservableProperty] private string _status = "Monitor keeps the last 60 seconds ready to replay. While monitoring, each contact you log gets its audio saved too.";

    public ObservableCollection<RecordingRow> Recordings { get; } = new();

    public BandDvrViewModel(SettingsService settingsService, BandRecorder recorder, ScopeRecorder scopeRecorder)
    {
        _settingsService = settingsService;
        _recorder = recorder;
        _scopeRecorder = scopeRecorder;
        _isMonitoring = recorder.IsCapturing;
        _isRecording = recorder.IsRecording;
        RefreshRecordings();
    }

    /// Replays the buffered waterfall history into the view's waterfall control.
    [RelayCommand]
    private void ReplayWaterfall()
    {
        var frames = _scopeRecorder.GetFrames();
        if (frames.Count == 0) { Status = "No waterfall history yet — the scope needs to be running."; return; }
        WaterfallReplayRequested?.Invoke(frames);
        Status = $"Replayed {frames.Count} waterfall frames (most recent at the bottom).";
    }

    [RelayCommand]
    private void StartMonitor()
    {
        if (_recorder.IsCapturing) { IsMonitoring = true; return; }
        try
        {
            string? device = _settingsService.Load().RemoteAudioCaptureDevice;
            _recorder.Start(string.IsNullOrWhiteSpace(device) ? null : device);
            IsMonitoring = true;
            Status = "Monitoring. Replay the last minute, record, and per-QSO audio are all live.";
        }
        catch (Exception ex) { Status = $"Could not start: {ex.Message}"; }
    }

    [RelayCommand]
    private void StopMonitor()
    {
        _recorder.Stop();
        IsMonitoring = false;
        IsRecording = false;
        Status = "Stopped.";
    }

    // Drive recording from the toggle's property change (not a Command) so the
    // TwoWay IsChecked binding doesn't fight the handler — the earlier Command+TwoWay
    // combination made the toggle stop itself and never record (audit finding).
    partial void OnIsRecordingChanged(bool value)
    {
        if (value)
        {
            if (!_recorder.IsCapturing) { Status = "Start monitoring first."; IsRecording = false; return; }
            try
            {
                string path = _recorder.StartRecording(BandRecorder.RecordingsDir);
                Status = $"Recording to {Path.GetFileName(path)}";
            }
            catch (Exception ex) { Status = $"Record error: {ex.Message}"; IsRecording = false; }
        }
        else if (_recorder.IsRecording)
        {
            _recorder.StopRecording();
            Status = "Recording saved.";
            RefreshRecordings();
        }
    }

    [RelayCommand]
    private Task ReplayLast30() => ReplayAsync(30);

    [RelayCommand]
    private Task ReplayLast60() => ReplayAsync(60);

    private async Task ReplayAsync(int seconds)
    {
        if (!_recorder.IsCapturing) { Status = "Start monitoring first."; return; }
        short[] pcm = _recorder.GetRewind(seconds);
        if (pcm.Length == 0) { Status = "Nothing buffered yet."; return; }
        var audio = new float[pcm.Length];
        for (int i = 0; i < pcm.Length; i++) audio[i] = pcm[i] / 32768f;
        Status = $"Replaying the last {Math.Min(seconds, pcm.Length / _recorder.SampleRate)} s…";
        try { await _player.PlayAsync(audio, _recorder.SampleRate); Status = "Replay done."; }
        catch (Exception ex) { Status = $"Replay error: {ex.Message}"; }
    }

    [RelayCommand]
    private void RefreshRecordings()
    {
        Recordings.Clear();
        long total = 0;
        foreach (string dir in new[] { BandRecorder.RecordingsDir, BandRecorder.QsoAudioDir })
        {
            if (!Directory.Exists(dir)) continue;
            // Audio clips (*.wav) and their per-QSO transcripts (*.txt) both live here,
            // so the operator can cull whichever pile up. Newest first.
            foreach (var fi in new DirectoryInfo(dir).GetFiles()
                         .Where(f => f.Extension.Equals(".wav", StringComparison.OrdinalIgnoreCase)
                                  || f.Extension.Equals(".txt", StringComparison.OrdinalIgnoreCase))
                         .OrderByDescending(f => f.LastWriteTime))
            {
                Recordings.Add(new RecordingRow(fi.Name, fi.FullName, SizeText(fi.Length)));
                total += fi.Length;
            }
        }
        TotalSize = $"{Recordings.Count} file(s), {SizeText(total)} total";
    }

    [RelayCommand]
    private void PlayRecording(RecordingRow? row)
    {
        if (row is null) return;
        // Opens in the default handler: a WAV plays, a .txt transcript opens in the editor.
        try { Process.Start(new ProcessStartInfo(row.Path) { UseShellExecute = true }); }
        catch (Exception ex) { Status = $"Could not open: {ex.Message}"; }
    }

    [RelayCommand]
    private async Task DeleteRecording(RecordingRow? row)
    {
        if (row is null) return;
        if (ConfirmDeleteAsync is { } confirm &&
            !await confirm($"Delete “{row.Name}”?")) return;
        try { File.Delete(row.Path); Status = $"Deleted {row.Name}."; }
        catch (Exception ex) { Status = $"Delete failed: {ex.Message}"; }
        RefreshRecordings();
    }

    [RelayCommand]
    private async Task DeleteAllRecordings()
    {
        if (Recordings.Count == 0) { Status = "Nothing to delete."; return; }
        if (ConfirmDeleteAsync is { } confirm &&
            !await confirm($"Delete ALL {Recordings.Count} file(s) — every recording and transcript listed here?")) return;
        int deleted = 0;
        foreach (var row in Recordings.ToList())
        {
            try { File.Delete(row.Path); deleted++; } catch { }
        }
        Status = $"Deleted {deleted} file(s).";
        RefreshRecordings();
    }

    [RelayCommand]
    private void OpenRecordingsFolder()
    {
        try
        {
            Directory.CreateDirectory(BandRecorder.RecordingsDir);
            Process.Start(new ProcessStartInfo(BandRecorder.RecordingsDir) { UseShellExecute = true });
        }
        catch (Exception ex) { Status = $"Could not open folder: {ex.Message}"; }
    }

    /// Disposes this window's audio player. Does NOT touch the shared BandRecorder /
    /// ScopeRecorder (owned by the main window).
    public void Dispose() => (_player as IDisposable)?.Dispose();

    private static string SizeText(long bytes) => bytes switch
    {
        >= 1_000_000 => $"{bytes / 1_000_000.0:F1} MB",
        >= 1_000 => $"{bytes / 1_000.0:F0} KB",
        _ => $"{bytes} B",
    };
}

public record RecordingRow(string Name, string Path, string SizeText);

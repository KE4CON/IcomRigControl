using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using IcomRigControl.RigModel;
using IcomRigControl.Services;

namespace IcomRigControl.UI.ViewModels;

/// <summary>
/// "Macros" window: write, save, and run named macros/scripts. Running a macro drives the
/// live radio through <see cref="TransceiverMacroActions"/>, so keying still honors
/// TransmitInhibited (Receive-Only) and the SWR guard, and a run always unkeys at the end.
/// The list persists in AppSettings (load-then-modify). See CLAUDE.md "W6 (b) Macro / scripting".
/// </summary>
public partial class MacrosViewModel : ViewModelBase
{
    private readonly Transceiver _tx;
    private readonly SettingsService _settings;
    private readonly ISpeechService _speech;
    private CancellationTokenSource? _cts;

    public ObservableCollection<Macro> Macros { get; } = new();
    public ObservableCollection<string> RunLog { get; } = new();

    /// <summary>"" = no key, else F1..F12 for quick-run from the main window.</summary>
    public IReadOnlyList<string> FunctionKeys { get; } =
        new[] { "", "F1", "F2", "F3", "F4", "F5", "F6", "F7", "F8", "F9", "F10", "F11", "F12" };

    [ObservableProperty] private Macro? _selectedMacro;
    [ObservableProperty] private string _editName = "";
    [ObservableProperty] private string _editScript = "";
    [ObservableProperty] private string _editFunctionKey = "";
    [ObservableProperty] private bool _isRunning;
    [ObservableProperty] private string _status = "Pick a macro or add one. Write one command per line, then Save and Run.";

    /// <summary>Set by the window's code-behind to show the "are you sure?" delete dialog.</summary>
    public Func<string, Task<bool>>? ConfirmDeleteAsync { get; set; }

    public MacrosViewModel(Transceiver transceiver, SettingsService settings)
    {
        _tx = transceiver;
        _settings = settings;
        _speech = SpeechServiceFactory.Create();
        foreach (var m in _settings.Load().Macros) Macros.Add(m);
        if (Macros.Count > 0) SelectedMacro = Macros[0];
    }

    partial void OnSelectedMacroChanged(Macro? value)
    {
        if (value is null) return;
        EditName = value.Name;
        EditScript = value.Script;
        EditFunctionKey = value.FunctionKey;
    }

    private void Persist()
    {
        var s = _settings.Load();          // load-then-modify: keep every other setting
        s.Macros = Macros.ToList();
        _settings.Save(s);
    }

    [RelayCommand]
    private void AddNew()
    {
        string name = Services.OperatingProfiles.MakeUniqueName(Macros.Select(m => m.Name), "New macro");
        var macro = new Macro(name,
            "# One command per line. Lines starting with # are notes.\n"
            + "FREQ 14.074\nMODE USB\nLOG Ready on 20 m",
            "");
        Macros.Add(macro);
        Persist();
        SelectedMacro = macro;
        Status = $"Added \"{name}\". Edit it on the right, then Save.";
    }

    [RelayCommand]
    private void Save()
    {
        if (SelectedMacro is null) { Status = "Nothing selected to save."; return; }
        string name = string.IsNullOrWhiteSpace(EditName) ? SelectedMacro.Name : EditName.Trim();

        // Validate the script before saving so a saved macro is always runnable.
        var parsed = MacroScript.Parse(EditScript);
        if (!parsed.Ok)
        {
            RunLog.Clear();
            foreach (var e in parsed.Errors) RunLog.Add($"Line {e.LineNumber}: {e.Message}");
            Status = $"Not saved — {parsed.Errors.Count} problem(s) in the script (see the list). Fix them and Save again.";
            return;
        }

        var updated = new Macro(name, EditScript ?? "", EditFunctionKey ?? "");
        int i = Macros.IndexOf(SelectedMacro);
        if (i >= 0) Macros[i] = updated;
        Persist();
        SelectedMacro = updated;
        Status = $"Saved \"{name}\". It looks good — {CountSteps(parsed.Program!)} step(s).";
    }

    [RelayCommand]
    private async Task Delete()
    {
        var macro = SelectedMacro;
        if (macro is null) return;
        if (ConfirmDeleteAsync is { } confirm &&
            !await confirm($"Delete the macro \"{macro.Name}\"?"))
            return;
        Macros.Remove(macro);
        Persist();
        SelectedMacro = Macros.FirstOrDefault();
        if (SelectedMacro is null) { EditName = ""; EditScript = ""; EditFunctionKey = ""; }
        Status = $"Deleted \"{macro.Name}\".";
    }

    [RelayCommand(CanExecute = nameof(CanRun))]
    private async Task Run()
    {
        if (SelectedMacro is null || IsRunning) return;

        var parsed = MacroScript.Parse(EditScript);
        if (!parsed.Ok)
        {
            RunLog.Clear();
            foreach (var e in parsed.Errors) RunLog.Add($"Line {e.LineNumber}: {e.Message}");
            Status = "Can't run — fix the script problems listed, then Save and Run.";
            return;
        }

        RunLog.Clear();
        string macroName = EditName;
        RunLog.Add($"▶ Running \"{macroName}\"…");
        IsRunning = true;
        RunCommand.NotifyCanExecuteChanged();

        _cts = new CancellationTokenSource();
        var actions = new TransceiverMacroActions(
            _tx,
            say: (text, ct) => _speech.IsAvailable ? _speech.SpeakAsync(text, ct) : Task.CompletedTask,
            log: msg => Append($"  {msg}"));
        var runner = new MacroRunner(actions);
        runner.StepStarting += (_, e) => Append($"  → {e.Text}");

        MacroRunResult result;
        try
        {
            result = await Task.Run(() => runner.RunAsync(parsed.Program!, _cts.Token));
        }
        catch (Exception ex)
        {
            result = MacroRunResult.Error;
            Append($"  Error: {ex.Message}");
        }

        IsRunning = false;
        RunCommand.NotifyCanExecuteChanged();
        _cts.Dispose();
        _cts = null;

        Status = result switch
        {
            MacroRunResult.Completed => $"Finished \"{macroName}\".",
            MacroRunResult.Stopped => $"Stopped \"{macroName}\".",
            _ => $"\"{macroName}\" ended with an error (see the log).",
        };
        Append("■ " + Status);
    }

    private bool CanRun() => !IsRunning;

    [RelayCommand]
    private void Stop()
    {
        _cts?.Cancel();
        Status = "Stopping…";
    }

    [RelayCommand]
    private void InsertExample()
    {
        EditScript =
            "# Example: call CQ on 20 m CW, three times, then listen.\n"
            + "FREQ 14.030\n"
            + "MODE CW\n"
            + "REPEAT 3\n"
            + "  CW CQ CQ DE KE4CON KE4CON K\n"
            + "  WAIT 3\n"
            + "END\n"
            + "LOG Finished calling CQ";
        Status = "Loaded an example into the editor. Save it, then Run.";
    }

    private static int CountSteps(MacroProgram program)
    {
        int n = 0;
        void Walk(IReadOnlyList<MacroNode> nodes)
        {
            foreach (var node in nodes)
            {
                if (node is RepeatNode rep) { n++; Walk(rep.Children); }
                else n++;
            }
        }
        Walk(program.Nodes);
        return n;
    }

    private void Append(string line)
    {
        if (Dispatcher.UIThread.CheckAccess()) RunLog.Add(line);
        else Dispatcher.UIThread.Post(() => RunLog.Add(line));
    }
}

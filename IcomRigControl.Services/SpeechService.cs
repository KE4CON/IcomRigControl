using System.Diagnostics;

namespace IcomRigControl.Services;

/// <summary>
/// Text-to-speech for the voice announcer. One method speaks a phrase; implementations
/// are per-platform and must NEVER throw (a missing engine just means nothing is said).
/// </summary>
public interface ISpeechService
{
    /// True if this platform can speak (e.g. espeak is installed on Linux).
    bool IsAvailable { get; }

    /// Speak the text. Returns when the utterance finishes (or immediately if speech is
    /// unavailable). Never throws — failures are swallowed so an announcement can't crash
    /// the caller or an event handler.
    Task SpeakAsync(string text, CancellationToken ct = default);
}

/// <summary>
/// The single place that picks the platform text-to-speech implementation — the same
/// pattern as AudioDevices (see CLAUDE.md's cross-platform lesson). Windows uses SAPI
/// through PowerShell (no extra NuGet), macOS the built-in `say`, Linux/Pi `espeak`.
/// </summary>
public static class SpeechServiceFactory
{
    public static ISpeechService Create()
    {
        if (OperatingSystem.IsWindows()) return new WindowsSpeechService();
        if (OperatingSystem.IsMacOS()) return new MacSpeechService();
        return new LinuxSpeechService(); // Linux / Raspberry Pi
    }
}

/// <summary>
/// Base for the shell-out TTS backends. The text is always written to the child
/// process's STDIN (never onto the command line), so there is no quoting or injection
/// risk whatever the operator types. Any failure is swallowed.
/// </summary>
internal abstract class ProcessSpeechService : ISpeechService
{
    public abstract bool IsAvailable { get; }

    protected abstract (string FileName, string Arguments) BuildCommand();

    public async Task SpeakAsync(string text, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(text) || !IsAvailable) return;
        try
        {
            (string fileName, string arguments) = BuildCommand();
            var psi = new ProcessStartInfo
            {
                FileName = fileName,
                Arguments = arguments,
                RedirectStandardInput = true,
                RedirectStandardError = true,
                RedirectStandardOutput = true,
                UseShellExecute = false,
                CreateNoWindow = true,
            };
            using var proc = Process.Start(psi);
            if (proc is null) return;
            await proc.StandardInput.WriteAsync(text).ConfigureAwait(false);
            proc.StandardInput.Close();
            await proc.WaitForExitAsync(ct).ConfigureAwait(false);
        }
        catch
        {
            // TTS is a convenience; never let it throw back to the caller.
        }
    }

    // Best-effort check that a command exists on PATH (used by the Linux backend).
    protected static bool CommandExists(string command)
    {
        try
        {
            string path = Environment.GetEnvironmentVariable("PATH") ?? "";
            foreach (string dir in path.Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries))
            {
                if (File.Exists(Path.Combine(dir, command))) return true;
            }
        }
        catch { /* best effort */ }
        return false;
    }
}

/// Windows SAPI via PowerShell. Reads the whole phrase from stdin and speaks it, so no
/// text ever appears on the command line. PowerShell + System.Speech ship with Windows.
internal sealed class WindowsSpeechService : ProcessSpeechService
{
    public override bool IsAvailable => OperatingSystem.IsWindows();

    protected override (string, string) BuildCommand() =>
        ("powershell",
         "-NoProfile -NonInteractive -Command " +
         "\"Add-Type -AssemblyName System.Speech; " +
         "$t=[Console]::In.ReadToEnd(); " +
         "(New-Object System.Speech.Synthesis.SpeechSynthesizer).Speak($t)\"");
}

/// macOS built-in `say`, which reads text from stdin when given no text arguments.
internal sealed class MacSpeechService : ProcessSpeechService
{
    public override bool IsAvailable => OperatingSystem.IsMacOS();
    protected override (string, string) BuildCommand() => ("say", "");
}

/// Linux / Raspberry Pi `espeak` (or `espeak-ng`), reading text from stdin. Available
/// only if one of them is installed; otherwise nothing is said (documented in the UI).
internal sealed class LinuxSpeechService : ProcessSpeechService
{
    private readonly string? _command =
        CommandExists("espeak") ? "espeak" :
        CommandExists("espeak-ng") ? "espeak-ng" : null;

    public override bool IsAvailable => _command is not null;
    protected override (string, string) BuildCommand() => (_command ?? "espeak", "--stdin");
}

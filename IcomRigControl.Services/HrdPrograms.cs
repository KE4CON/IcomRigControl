using System.Diagnostics;

namespace IcomRigControl.Services;

/// <summary>One of the programs that make up Ham Radio Deluxe.</summary>
/// <param name="Name">The name HRD's own site uses.</param>
/// <param name="ExeName">Its program file, inside the Ham Radio Deluxe folder.</param>
/// <param name="AfterStart">What the operator needs to know once it is starting.</param>
public sealed record HrdProgram(string Name, string ExeName, string AfterStart)
{
    public string ProcessName => Path.GetFileNameWithoutExtension(ExeName);
}

/// <summary>
/// The five Ham Radio Deluxe programs and where they are. HRD's site lists the five. The folder and
/// HRDLogbook.exe come from HRD's own support sheet for V6 (Logbook fix for Windows 1709); the other
/// file names come from the installed-file lists of 6.5 and 6.7 on advanceduninstaller.com (community).
/// We only start the programs; their settings are never touched.
/// </summary>
public static class HrdPrograms
{
    private const string NeedsOwnRadioPath =
        "It gets the radio from HRD Rig Control, which needs its own connection to the radio (see the note below).";

    public static HrdProgram RigControl { get; } = new("Rig Control", "HamRadioDeluxe.exe",
        "It needs its own connection to the radio (see the note below).");

    public static IReadOnlyList<HrdProgram> All { get; } = new[]
    {
        RigControl,
        new HrdProgram("Logbook", "HRDLogbook.exe", "It needs no radio connection."),
        new HrdProgram("DM780", "Digital Master.exe", NeedsOwnRadioPath),
        new HrdProgram("Satellite Tracking", "HRDSatTrack.exe", NeedsOwnRadioPath),
        new HrdProgram("Rotor Control", "HRDRotator.exe", "Choose your rotor controller in its own window."),
    };

    /// <summary>
    /// The program file, or null. <paramref name="userPath"/> is the operator's own choice: the Ham Radio
    /// Deluxe folder or any program in it. It wins when the program is there.
    /// </summary>
    public static string? Find(HrdProgram program, string? userPath) =>
        Find(program, userPath, CompanionLauncher.CandidatePaths(CompanionApp.Hrd));

    /// Testable core, with the usual places passed in.
    public static string? Find(HrdProgram program, string? userPath, IReadOnlyList<string> usualPlaces)
    {
        foreach (string place in usualPlaces.Prepend(userPath?.Trim().Trim('"') ?? ""))
        {
            if (place.Length == 0) continue;
            string? folder = Directory.Exists(place) ? place : Path.GetDirectoryName(place);
            if (string.IsNullOrEmpty(folder)) continue;
            string file = Path.Combine(folder, program.ExeName);
            if (File.Exists(file)) return file;
        }
        return null;
    }

    public static bool IsRunning(HrdProgram program)
    {
        try
        {
            var running = Process.GetProcessesByName(program.ProcessName);
            foreach (var process in running) process.Dispose();
            return running.Length > 0;
        }
        catch (Exception) { return false; } // not knowing must not stop the start
    }
}

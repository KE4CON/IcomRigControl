using System;
using System.IO;

namespace IcomRigControl.Services;

/// <summary>
/// Safely points WSJT-X at IcomRigControl's rig server by editing its
/// <c>WSJT-X.ini</c> file. WSJT-X stores its settings as a Qt QSettings INI; the
/// rig name and network port live in the <c>[Configuration]</c> section as PLAIN
/// strings (verified against WSJT-X's own <c>Configuration.cpp</c>:
/// <c>settings_->setValue("Rig", rig_params_.rig_name)</c> where <c>rig_name</c> is a
/// QString, and <c>setValue("CATNetworkPort", rig_params_.network_port)</c>, a
/// QString "host:port"). We therefore write ONLY those two keys.
///
/// We deliberately do NOT touch <c>PTTMethod</c> or <c>SplitMode</c>: WSJT-X stores
/// those as enum values wrapped in a <c>QVariant</c> with custom <c>QDataStream</c>
/// operators, which QSettings serializes as an opaque <c>@Variant(...)</c> binary blob
/// whose exact bytes differ across Qt/WSJT-X versions. Hand-writing that blob risks
/// corrupting the file, so the user sets "PTT Method = CAT" (and, if wanted,
/// "Split Operating = Fake It") once in the WSJT-X GUI — those persist.
///
/// The edit is surgical: every other line, and the file's line-ending style, is kept
/// byte-for-byte. If the file has no <c>[Configuration]</c> section (an unconfigured or
/// never-run WSJT-X), we refuse rather than synthesize a whole settings file — the
/// caller then falls back to on-screen guidance.
/// </summary>
public static class WsjtxConfigurator
{
    /// The rig-name string WSJT-X uses for a Hamlib NET rigctl (network) radio — the
    /// label shown in its Settings → Radio "Rig" dropdown. Stored verbatim as the
    /// "Rig" value. If a future WSJT-X spells it differently, WSJT-X simply falls back
    /// to "None" (harmless — the user re-picks it from the dropdown, which also works).
    public const string HamlibNetRigName = "Hamlib NET rigctl";

    /// <summary>
    /// Returns <paramref name="iniText"/> with the <c>[Configuration]</c> section's
    /// <c>Rig</c> and <c>CATNetworkPort</c> keys set to the given values, or null if
    /// there is no <c>[Configuration]</c> section (caller should guide the user instead).
    /// Pure and allocation-simple so it is fully unit-testable; every other line and the
    /// detected line-ending style are preserved.
    /// </summary>
    public static string? ApplyRigSettings(string iniText, string rigName, string networkPort)
    {
        if (iniText is null) throw new ArgumentNullException(nameof(iniText));

        string eol = iniText.Contains("\r\n") ? "\r\n" : "\n";
        bool endedWithEol = iniText.EndsWith("\n");
        var split = iniText.Replace("\r\n", "\n").Split('\n');
        // If the text ended with a newline, Split produced a trailing "" element; drop it
        // so we don't reintroduce a blank line (the trailing EOL is restored at the end).
        int count = split.Length;
        if (endedWithEol && count > 0 && split[count - 1].Length == 0) count--;
        var lines = new System.Collections.Generic.List<string>(count + 2);
        for (int i = 0; i < count; i++) lines.Add(split[i]);

        // Locate [Configuration] and the exclusive end of its section (next header or EOF).
        int header = -1, end = lines.Count;
        for (int i = 0; i < lines.Count; i++)
        {
            string t = lines[i].Trim();
            if (header < 0)
            {
                if (t.Equals("[Configuration]", StringComparison.Ordinal)) header = i;
            }
            else if (t.StartsWith('[') && t.EndsWith(']')) { end = i; break; }
        }
        if (header < 0) return null; // no [Configuration] section — do not synthesize

        // Replace existing keys in place; remember which we found.
        bool haveRig = false, havePort = false;
        for (int i = header + 1; i < end; i++)
        {
            string t = lines[i].TrimStart();
            if (IsKey(t, "Rig")) { lines[i] = $"Rig={rigName}"; haveRig = true; }
            else if (IsKey(t, "CATNetworkPort")) { lines[i] = $"CATNetworkPort={networkPort}"; havePort = true; }
        }

        // Insert any missing key directly after the [Configuration] header line.
        if (!havePort) lines.Insert(header + 1, $"CATNetworkPort={networkPort}");
        if (!haveRig) lines.Insert(header + 1, $"Rig={rigName}");

        string joined = string.Join(eol, lines);
        if (endedWithEol) joined += eol;
        return joined;
    }

    private static bool IsKey(string trimmedStart, string key)
    {
        // Qt writes "Key=Value" with no spaces; accept optional spaces defensively.
        if (!trimmedStart.StartsWith(key, StringComparison.Ordinal)) return false;
        int i = key.Length;
        while (i < trimmedStart.Length && trimmedStart[i] == ' ') i++;
        return i < trimmedStart.Length && trimmedStart[i] == '=';
    }

    /// <summary>The default WSJT-X.ini path for the current OS, or null if unknown.</summary>
    public static string? DefaultIniPath()
    {
        try
        {
            if (OperatingSystem.IsWindows())
            {
                string local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
                return Path.Combine(local, "WSJT-X", "WSJT-X.ini");
            }
            string home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            // macOS and Linux: WSJT-X uses the Qt config location.
            if (OperatingSystem.IsMacOS())
                return Path.Combine(home, "Library", "Preferences", "WSJT-X", "WSJT-X.ini");
            return Path.Combine(home, ".config", "WSJT-X", "WSJT-X.ini");
        }
        catch { return null; }
    }

    /// <summary>The outcome of trying to auto-configure WSJT-X.</summary>
    public enum Result
    {
        Configured,       // the file was edited and backed up
        FileNotFound,     // no WSJT-X.ini — guide the user instead
        NoConfigSection,  // file exists but has no [Configuration] — guide instead
        WsjtxRunning,     // refused: WSJT-X is open and would overwrite our edit on exit
        Error,            // an I/O error occurred (see message)
    }

    /// <summary>
    /// Points the WSJT-X.ini at <paramref name="networkPort"/> (e.g. "127.0.0.1:4532").
    /// Backs the file up first and refuses while WSJT-X is running. Returns the outcome
    /// and, on backup, the backup path. Never throws.
    /// </summary>
    public static (Result Outcome, string? BackupPath, string? Message) Configure(
        string iniPath, string networkPort, bool wsjtxRunning)
    {
        try
        {
            if (wsjtxRunning)
                return (Result.WsjtxRunning, null,
                    "WSJT-X is open. Close it first — it rewrites its settings when it exits, which would undo this change.");

            if (!File.Exists(iniPath))
                return (Result.FileNotFound, null, $"No WSJT-X.ini found at {iniPath}.");

            string original = File.ReadAllText(iniPath);
            string? updated = ApplyRigSettings(original, HamlibNetRigName, networkPort);
            if (updated is null)
                return (Result.NoConfigSection, null,
                    "WSJT-X.ini has no [Configuration] section yet. Run WSJT-X once, then try again (or set the rig by hand).");

            if (updated == original)
                return (Result.Configured, null, "WSJT-X was already pointed at IcomRigControl — no change needed.");

            string backup = iniPath + ".icomrigcontrol-backup-" +
                            DateTime.Now.ToString("yyyyMMdd-HHmmss");
            File.Copy(iniPath, backup, overwrite: false);

            // Write atomically: temp file then replace, so a crash can't truncate the ini.
            string temp = iniPath + ".icomrigcontrol-tmp";
            File.WriteAllText(temp, updated);
            File.Copy(temp, iniPath, overwrite: true);
            File.Delete(temp);

            return (Result.Configured, backup,
                $"WSJT-X now points at {networkPort}. Original saved as {Path.GetFileName(backup)}. " +
                "In WSJT-X, set Settings → Radio → PTT Method to CAT (one time).");
        }
        catch (Exception ex)
        {
            return (Result.Error, null, $"Could not update WSJT-X.ini: {ex.Message}");
        }
    }
}

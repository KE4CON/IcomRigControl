using System;
using System.IO;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace IcomRigControl.Services;

/// <summary>
/// The Winlink transport IcomRigControl drives Pat with. Operator-selected, never a
/// silent auto-switch (EMCOMM "always know which path is live"): Pactor is primary,
/// VARA is a Windows-only fallback, Telnet is the last resort.
/// </summary>
public enum WinlinkTransport
{
    /// <summary>SCS Pactor hardware modem — cross-platform, primary.</summary>
    Pactor,
    /// <summary>VARA HF (sound-card modem) — Windows only, fallback.</summary>
    VaraHf,
    /// <summary>VARA FM (sound-card modem) — Windows only, fallback.</summary>
    VaraFm,
    /// <summary>Telnet over the internet — always available, last resort.</summary>
    Telnet,
}

/// <summary>
/// Which Pactor driver Pat should use. Grounded on Pat's <c>cfg/pactor_engine.go</c>:
/// the only valid JSON values are <c>"serial"</c> (serial-attached TNC via ptc-go) and
/// <c>"ptb"</c> (PACTOR-TCP-Bridge, new in Pat v1.1.0).
/// </summary>
public enum PatPactorEngine
{
    Serial,
    Ptb,
}

/// <summary>
/// The IcomRigControl-owned settings written into Pat's <c>config.json</c>. Only the
/// fields the cockpit owns are listed; every other Pat setting in an existing file is
/// preserved untouched (load-then-modify).
/// </summary>
public sealed record PatConfigInput
{
    /// <summary>Operator call sign → Pat <c>mycall</c>.</summary>
    public string MyCall { get; init; } = "";

    /// <summary>
    /// 6-character Maidenhead grid → Pat <c>locator</c>. Pat v1.1.0 REQUIRES a valid
    /// 6-char locator, so a blank or wrong-length value is left out rather than written
    /// (the writer never fabricates one).
    /// </summary>
    public string Locator { get; init; } = "";

    /// <summary>Pat's own web UI listen address → <c>http_addr</c> (e.g. "localhost:8080").</summary>
    public string HttpAddr { get; init; } = "localhost:8080";

    /// <summary>
    /// The name of the hamlib rig entry pointed at IcomRigControl's Rig Server, and the
    /// value referenced by each modem block's <c>rig</c> field. "icomrigcontrol" by default.
    /// </summary>
    public string RigName { get; init; } = "icomrigcontrol";

    /// <summary>
    /// The IcomRigControl Rig Server (rigctld) address Pat should dial for CAT/frequency,
    /// as "host:port" → the hamlib rig entry's <c>address</c> (e.g. "localhost:4532").
    /// </summary>
    public string RigctldAddress { get; init; } = "localhost:4532";

    /// <summary>The transport whose modem block this write configures.</summary>
    public WinlinkTransport Transport { get; init; } = WinlinkTransport.Pactor;

    // --- Pactor ---
    public PatPactorEngine PactorEngine { get; init; } = PatPactorEngine.Serial;
    /// <summary>Serial device of the SCS modem, e.g. "COM3" or "/dev/ttyUSB0" (serial engine).</summary>
    public string PactorPath { get; init; } = "";
    /// <summary>Serial baud for the SCS modem (Pat default 57600).</summary>
    public int PactorBaud { get; init; } = 57600;
    /// <summary>PACTOR-TCP-Bridge command address, e.g. "localhost:8300" (ptb engine).</summary>
    public string PtbAddr { get; init; } = "localhost:8300";

    // --- VARA (HF or FM) ---
    /// <summary>VARA modem command address, "host:port" (Pat default "localhost:8300"); data port is cmd+1.</summary>
    public string VaraAddr { get; init; } = "localhost:8300";
    /// <summary>VARA listen bandwidth in Hz (HF: 500/2300/2750). 0 = leave Pat's default.</summary>
    public int VaraBandwidth { get; init; }
    /// <summary>
    /// true → hamlib (our Rig Server) keys PTT, so IcomRigControl's TX-Inhibit + SWR guard
    /// stay in force. false → VOX / a modem-owned PTT line (the UI must warn that the guard
    /// is then bypassed).
    /// </summary>
    public bool VaraPttControl { get; init; } = true;
}

/// <summary>
/// Writes IcomRigControl's settings into Pat's <c>config.json</c> — the "Point Pat at
/// IcomRigControl" auto-config. Pat's config is JSON (unlike WSJT-X's opaque QSettings
/// blobs), so unlike <see cref="WsjtxConfigurator"/> this is a clean parse → merge →
/// re-serialize: every key we don't own is preserved exactly, and only the identity, the
/// hamlib rig entry, and the one selected transport's modem block are set.
///
/// EVERY field name and value here is grounded on Pat v1.1.0's own source
/// (<c>cfg/config.go</c>, <c>cfg/pactor_engine.go</c>, <c>cfg/locator.go</c>,
/// <c>internal/directories/directories.go</c>) — not assumed. See PatConfigWriterTests.
/// </summary>
public static class PatConfigWriter
{
    /// <summary>
    /// Returns <paramref name="existingJson"/> with IcomRigControl's keys merged in, as a
    /// pretty-printed JSON string. Pass null or empty to start from an empty object (Pat
    /// fills in its own defaults for everything we don't set). Preserves all other keys.
    /// Throws <see cref="JsonException"/> only if non-empty input is not valid JSON — the
    /// caller decides whether to surface that or start fresh.
    /// </summary>
    public static string ApplyTransportConfig(string? existingJson, PatConfigInput input)
    {
        if (input is null) throw new ArgumentNullException(nameof(input));

        JsonObject root;
        if (string.IsNullOrWhiteSpace(existingJson))
        {
            root = new JsonObject();
        }
        else
        {
            var parsed = JsonNode.Parse(existingJson) as JsonObject
                         ?? throw new JsonException("Pat config root is not a JSON object.");
            root = parsed;
        }

        // --- Identity ---
        root["mycall"] = input.MyCall ?? "";

        // Pat v1.1.0 requires a valid 6-char locator; only write a well-formed one, never
        // fabricate. A blank/short value is left to Pat's existing value or its own prompt.
        string loc = (input.Locator ?? "").Trim();
        if (loc.Length == 6) root["locator"] = loc;

        if (!string.IsNullOrWhiteSpace(input.HttpAddr)) root["http_addr"] = input.HttpAddr;

        // --- Hamlib rig entry pointed at our Rig Server (rigctld over TCP) ---
        string rigName = string.IsNullOrWhiteSpace(input.RigName) ? "icomrigcontrol" : input.RigName;
        if (root["hamlib_rigs"] is not JsonObject rigs)
        {
            rigs = new JsonObject();
            root["hamlib_rigs"] = rigs;
        }
        rigs[rigName] = new JsonObject
        {
            ["network"] = "tcp",
            ["address"] = string.IsNullOrWhiteSpace(input.RigctldAddress) ? "localhost:4532" : input.RigctldAddress,
            ["VFO"] = "",
        };

        // --- The selected transport's modem block ---
        switch (input.Transport)
        {
            case WinlinkTransport.Pactor:
            {
                var pactor = new JsonObject
                {
                    ["engine"] = input.PactorEngine == PatPactorEngine.Ptb ? "ptb" : "serial",
                    ["path"] = input.PactorPath ?? "",
                    ["baudrate"] = input.PactorBaud,
                    ["rig"] = rigName,
                    ["custom_init_script"] = GetExistingString(root, "pactor", "custom_init_script"),
                };
                root["pactor"] = pactor;
                if (input.PactorEngine == PatPactorEngine.Ptb)
                {
                    root["pactor_ptb"] = new JsonObject
                    {
                        ["addr"] = string.IsNullOrWhiteSpace(input.PtbAddr) ? "localhost:8300" : input.PtbAddr,
                    };
                }
                break;
            }
            case WinlinkTransport.VaraHf:
            case WinlinkTransport.VaraFm:
            {
                string key = input.Transport == WinlinkTransport.VaraHf ? "varahf" : "varafm";
                var vara = new JsonObject
                {
                    ["addr"] = string.IsNullOrWhiteSpace(input.VaraAddr) ? "localhost:8300" : input.VaraAddr,
                    ["rig"] = rigName,
                    ["ptt_ctrl"] = input.VaraPttControl,
                };
                // bandwidth has `omitempty` in Pat — only write a real one.
                if (input.VaraBandwidth > 0) vara["bandwidth"] = input.VaraBandwidth;
                root[key] = vara;
                break;
            }
            case WinlinkTransport.Telnet:
                // Telnet needs no modem block — Pat ships a default telnet connect alias
                // (telnet://{mycall}:CMSTelnet@cms.winlink.org:8772/wl2k). Nothing to set.
                break;
        }

        return root.ToJsonString(new JsonSerializerOptions { WriteIndented = true });
    }

    /// <summary>Reads an existing nested string value, or "" — so we don't clobber e.g. a custom init script.</summary>
    private static string GetExistingString(JsonObject root, string section, string key)
    {
        if (root[section] is JsonObject obj && obj[key] is JsonValue v && v.TryGetValue(out string? s) && s is not null)
            return s;
        return "";
    }

    /// <summary>
    /// Pat v1.1.0's default <c>config.json</c> path for the current OS. Pat uses the XDG
    /// base directories (via adrg/xdg) under an app folder named "pat", and auto-migrates a
    /// legacy <c>~/.wl2k</c> itself, so we target the NEW location:
    ///   • Windows: %LOCALAPPDATA%\pat\config.json
    ///   • Linux:   $XDG_CONFIG_HOME/pat/config.json  (else ~/.config/pat/config.json)
    ///   • macOS:   ~/Library/Application Support/pat/config.json
    /// Returns null if the base directory can't be resolved (never throws).
    /// </summary>
    public static string? DefaultConfigPath()
    {
        try
        {
            if (OperatingSystem.IsWindows())
            {
                string local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
                return Path.Combine(local, "pat", "config.json");
            }
            string home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            if (OperatingSystem.IsMacOS())
                return Path.Combine(home, "Library", "Application Support", "pat", "config.json");
            // Linux / Pi: honor XDG_CONFIG_HOME, else ~/.config.
            string xdg = Environment.GetEnvironmentVariable("XDG_CONFIG_HOME") ?? "";
            string configHome = string.IsNullOrWhiteSpace(xdg) ? Path.Combine(home, ".config") : xdg;
            return Path.Combine(configHome, "pat", "config.json");
        }
        catch { return null; }
    }

    /// <summary>
    /// The path to the Pat binary bundled with IcomRigControl, if present. Packaging stages it
    /// at <c>&lt;app folder&gt;/pat/pat</c> (<c>pat.exe</c> on Windows) via scripts/fetch-pat.sh.
    /// Returns null when no bundled copy is shipped (the operator then points at their own Pat).
    /// </summary>
    public static string? BundledPatPath()
    {
        try
        {
            string exe = OperatingSystem.IsWindows() ? "pat.exe" : "pat";
            string p = Path.Combine(AppContext.BaseDirectory, "pat", exe);
            return File.Exists(p) ? p : null;
        }
        catch { return null; }
    }

    /// <summary>The outcome of writing Pat's config.</summary>
    public enum Result
    {
        Written,       // the file was written (and backed up if it existed)
        NoChange,      // the file already matched — nothing written
        InvalidJson,   // the existing file was not valid JSON — refused, so we never destroy it
        Error,         // an I/O error occurred (see message)
    }

    /// <summary>
    /// Writes <paramref name="input"/> into the Pat config at <paramref name="configPath"/>,
    /// preserving every other setting. Backs up an existing file first and writes atomically
    /// (temp + replace) — the same discipline as <see cref="WsjtxConfigurator"/>. If the
    /// existing file is not valid JSON, refuses (returns <see cref="Result.InvalidJson"/>)
    /// rather than overwrite a file Pat may have hand-tuned. Never throws.
    /// </summary>
    public static (Result Outcome, string? BackupPath, string? Message) Configure(
        string configPath, PatConfigInput input)
    {
        try
        {
            string? existing = null;
            bool exists = File.Exists(configPath);
            if (exists)
            {
                existing = File.ReadAllText(configPath);
                if (!string.IsNullOrWhiteSpace(existing))
                {
                    try { _ = JsonNode.Parse(existing); }
                    catch (JsonException)
                    {
                        return (Result.InvalidJson, null,
                            $"Pat's config at {configPath} is not valid JSON. Not touching it — " +
                            "fix or remove it (or let Pat regenerate it), then try again.");
                    }
                }
            }

            string updated = ApplyTransportConfig(existing, input);

            if (exists && existing is not null && JsonEquivalent(existing, updated))
                return (Result.NoChange, null, "Pat was already pointed at IcomRigControl — no change needed.");

            string? dir = Path.GetDirectoryName(configPath);
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);

            string? backup = null;
            if (exists)
            {
                backup = configPath + ".icomrigcontrol-backup-" + DateTime.Now.ToString("yyyyMMdd-HHmmss");
                File.Copy(configPath, backup, overwrite: false);
            }

            string temp = configPath + ".icomrigcontrol-tmp";
            File.WriteAllText(temp, updated);
            File.Copy(temp, configPath, overwrite: true);
            File.Delete(temp);

            string where = backup is null ? "" : $" Original saved as {Path.GetFileName(backup)}.";
            return (Result.Written, backup,
                $"Pat now points at IcomRigControl's Rig Server ({input.RigctldAddress}) for {input.Transport}.{where}");
        }
        catch (Exception ex)
        {
            return (Result.Error, null, $"Could not write Pat config: {ex.Message}");
        }
    }

    /// <summary>True if two JSON texts are structurally equal (ignores formatting/key order differences only in whitespace).</summary>
    private static bool JsonEquivalent(string a, string b)
    {
        try
        {
            var na = JsonNode.Parse(a);
            var nb = JsonNode.Parse(b);
            string ca = na?.ToJsonString() ?? "";
            string cb = nb?.ToJsonString() ?? "";
            return ca == cb;
        }
        catch { return false; }
    }
}

using System.IO;
using System.Text.Json;
using System.Text.Json.Nodes;
using IcomRigControl.Services;
using Xunit;

namespace IcomRigControl.Tests;

/// <summary>
/// Tests for the pure Pat config writer. Field names/values are asserted against Pat
/// v1.1.0's real schema (cfg/config.go, cfg/pactor_engine.go, cfg/locator.go) — the
/// interop surface — not merely round-tripped. The merge-preserves-unknown-keys behavior
/// is the load-then-modify guarantee (never silently reset another program's settings).
/// </summary>
public class PatConfigWriterTests
{
    private static JsonNode Parse(string s) => JsonNode.Parse(s)!;

    private static PatConfigInput Base() => new()
    {
        MyCall = "KE4CON",
        Locator = "EN60ek",
        HttpAddr = "localhost:8080",
        RigName = "icomrigcontrol",
        RigctldAddress = "localhost:4532",
    };

    [Fact]
    public void Pactor_Serial_WritesGroundedBlockAndRig()
    {
        var input = Base() with
        {
            Transport = WinlinkTransport.Pactor,
            PactorEngine = PatPactorEngine.Serial,
            PactorPath = "COM3",
            PactorBaud = 57600,
        };
        var cfg = Parse(PatConfigWriter.ApplyTransportConfig(null, input));

        Assert.Equal("KE4CON", (string)cfg["mycall"]!);
        Assert.Equal("EN60ek", (string)cfg["locator"]!);
        Assert.Equal("localhost:8080", (string)cfg["http_addr"]!);

        // hamlib rig entry pointed at our Rig Server
        var rig = cfg["hamlib_rigs"]!["icomrigcontrol"]!;
        Assert.Equal("tcp", (string)rig["network"]!);
        Assert.Equal("localhost:4532", (string)rig["address"]!);

        var pactor = cfg["pactor"]!;
        Assert.Equal("serial", (string)pactor["engine"]!);
        Assert.Equal("COM3", (string)pactor["path"]!);
        Assert.Equal(57600, (int)pactor["baudrate"]!);
        Assert.Equal("icomrigcontrol", (string)pactor["rig"]!);
        // Serial engine: no pactor_ptb block forced in.
        Assert.Null(cfg["pactor_ptb"]);
    }

    [Fact]
    public void Pactor_Ptb_WritesPtbAddrBlock()
    {
        var input = Base() with
        {
            Transport = WinlinkTransport.Pactor,
            PactorEngine = PatPactorEngine.Ptb,
            PtbAddr = "localhost:8300",
        };
        var cfg = Parse(PatConfigWriter.ApplyTransportConfig(null, input));
        Assert.Equal("ptb", (string)cfg["pactor"]!["engine"]!);
        Assert.Equal("localhost:8300", (string)cfg["pactor_ptb"]!["addr"]!);
    }

    [Fact]
    public void VaraHf_WritesAddrRigPttAndBandwidth()
    {
        var input = Base() with
        {
            Transport = WinlinkTransport.VaraHf,
            VaraAddr = "localhost:8300",
            VaraBandwidth = 2300,
            VaraPttControl = true,
        };
        var cfg = Parse(PatConfigWriter.ApplyTransportConfig(null, input));
        var vara = cfg["varahf"]!;
        Assert.Equal("localhost:8300", (string)vara["addr"]!);
        Assert.Equal("icomrigcontrol", (string)vara["rig"]!);
        Assert.True((bool)vara["ptt_ctrl"]!);
        Assert.Equal(2300, (int)vara["bandwidth"]!);
        Assert.Null(cfg["varafm"]); // only the chosen transport's block is touched
    }

    [Fact]
    public void VaraFm_UsesVarafmKey_AndOmitsZeroBandwidth()
    {
        var input = Base() with
        {
            Transport = WinlinkTransport.VaraFm,
            VaraAddr = "localhost:8300",
            VaraBandwidth = 0, // omitempty in Pat — must not be written
        };
        var cfg = Parse(PatConfigWriter.ApplyTransportConfig(null, input));
        var vara = (JsonObject)cfg["varafm"]!;
        Assert.Equal("localhost:8300", (string)vara["addr"]!);
        Assert.False(vara.ContainsKey("bandwidth"));
    }

    [Fact]
    public void Telnet_WritesIdentityAndRig_ButNoModemBlock()
    {
        var input = Base() with { Transport = WinlinkTransport.Telnet };
        var cfg = Parse(PatConfigWriter.ApplyTransportConfig(null, input));
        Assert.Equal("KE4CON", (string)cfg["mycall"]!);
        Assert.NotNull(cfg["hamlib_rigs"]!["icomrigcontrol"]);
        // No modem block synthesized for Telnet.
        Assert.Null(cfg["pactor"]);
        Assert.Null(cfg["varahf"]);
    }

    [Fact]
    public void Merge_PreservesUnknownKeys_AndExistingCustomInitScript()
    {
        // An existing Pat config with settings we don't own plus a hand-tuned init script.
        string existing = """
        {
          "mycall": "OLDCALL",
          "secure_login_password": "s3cret",
          "service_codes": ["PUBLIC"],
          "connect_aliases": { "home": "telnet://..." },
          "pactor": { "engine": "serial", "path": "COM1", "baudrate": 38400, "custom_init_script": "/home/me/init.tnc" },
          "mailbox_path": "/mnt/mail"
        }
        """;
        var input = Base() with { Transport = WinlinkTransport.Pactor, PactorPath = "COM3", PactorBaud = 57600 };
        var cfg = Parse(PatConfigWriter.ApplyTransportConfig(existing, input));

        // Our keys win.
        Assert.Equal("KE4CON", (string)cfg["mycall"]!);
        Assert.Equal("COM3", (string)cfg["pactor"]!["path"]!);
        // The hand-tuned init script survives.
        Assert.Equal("/home/me/init.tnc", (string)cfg["pactor"]!["custom_init_script"]!);
        // Settings we don't own are preserved untouched.
        Assert.Equal("s3cret", (string)cfg["secure_login_password"]!);
        Assert.Equal("/mnt/mail", (string)cfg["mailbox_path"]!);
        Assert.Equal("telnet://...", (string)cfg["connect_aliases"]!["home"]!);
    }

    [Fact]
    public void ShortOrBlankLocator_IsNotWritten()
    {
        // Pat v1.1.0 requires a valid 6-char locator — never fabricate/write a bad one.
        var fourChar = Base() with { Locator = "EN60", Transport = WinlinkTransport.Telnet };
        var cfg = Parse(PatConfigWriter.ApplyTransportConfig(null, fourChar));
        Assert.Null(cfg["locator"]);

        var blank = Base() with { Locator = "", Transport = WinlinkTransport.Telnet };
        var cfg2 = Parse(PatConfigWriter.ApplyTransportConfig(null, blank));
        Assert.Null(cfg2["locator"]);
    }

    [Fact]
    public void Configure_WritesFile_BacksUp_AndReportsNoChangeOnSecondRun()
    {
        string dir = Path.Combine(Path.GetTempPath(), "irc-pat-" + System.Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        string path = Path.Combine(dir, "config.json");
        try
        {
            var input = Base() with { Transport = WinlinkTransport.Pactor, PactorPath = "COM3" };

            // First write: file didn't exist → Written, no backup.
            var (r1, backup1, _) = PatConfigWriter.Configure(path, input);
            Assert.Equal(PatConfigWriter.Result.Written, r1);
            Assert.Null(backup1);
            Assert.True(File.Exists(path));
            Assert.Equal("COM3", (string)Parse(File.ReadAllText(path))["pactor"]!["path"]!);

            // Second identical write → NoChange.
            var (r2, _, _) = PatConfigWriter.Configure(path, input);
            Assert.Equal(PatConfigWriter.Result.NoChange, r2);

            // A real change → Written, and the previous file is backed up.
            var changed = input with { PactorPath = "COM7" };
            var (r3, backup3, _) = PatConfigWriter.Configure(path, changed);
            Assert.Equal(PatConfigWriter.Result.Written, r3);
            Assert.NotNull(backup3);
            Assert.True(File.Exists(backup3!));
            Assert.Equal("COM7", (string)Parse(File.ReadAllText(path))["pactor"]!["path"]!);
        }
        finally
        {
            try { Directory.Delete(dir, recursive: true); } catch { }
        }
    }

    [Fact]
    public void Configure_RefusesToClobberInvalidJson()
    {
        string dir = Path.Combine(Path.GetTempPath(), "irc-pat-" + System.Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        string path = Path.Combine(dir, "config.json");
        try
        {
            File.WriteAllText(path, "{ this is not valid json ");
            var (r, _, _) = PatConfigWriter.Configure(path, Base() with { Transport = WinlinkTransport.Telnet });
            Assert.Equal(PatConfigWriter.Result.InvalidJson, r);
            // The bad file is left exactly as it was — we never destroy it.
            Assert.Equal("{ this is not valid json ", File.ReadAllText(path));
        }
        finally
        {
            try { Directory.Delete(dir, recursive: true); } catch { }
        }
    }

    [Fact]
    public void DefaultConfigPath_EndsWithPatConfigJson()
    {
        string? p = PatConfigWriter.DefaultConfigPath();
        Assert.NotNull(p);
        // Pat v1.1.0 uses <config-home>/pat/config.json on every OS.
        Assert.EndsWith(Path.Combine("pat", "config.json"), p!);
    }
}

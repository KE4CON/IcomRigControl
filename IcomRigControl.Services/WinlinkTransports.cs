using System;
using System.Collections.Generic;

namespace IcomRigControl.Services;

/// <summary>
/// Whether a transport's prerequisites are met, with a plain-language reason when not.
/// (e.g. "VARA is not running — start VARA HF first.")
/// </summary>
public sealed record TransportReadiness(bool Ready, string Message);

/// <summary>
/// The things a transport needs in place before it can be used. Supplied by the caller
/// (the UI checks the real world — serial ports present, VARA.exe running, internet
/// reachable); the readiness logic over them is pure and testable.
/// </summary>
public sealed record TransportPrerequisites(
    bool ScsSerialPortPresent = false,
    bool VaraRunning = false,
    bool InternetReachable = false);

/// <summary>
/// The operator-selected Winlink transport policy: preference order, platform gating, the
/// "try next fallback" step, which transports hold the PC sound card, and a pure readiness
/// check. ALL of this is pure and unit-tested — no I/O, no process/socket calls. The design
/// (docs/internal/planning/WINLINK_INTEGRATION_DESIGN.md) mandates MANUAL selection, never a
/// silent auto-switch: the operator must always know which path is live. "Try next fallback"
/// is an explicit operator action that this helper just computes the target for.
/// </summary>
public static class WinlinkTransports
{
    /// <summary>
    /// Preference order (EMCOMM "always have a fallback"): Pactor (cross-platform, primary),
    /// then VARA HF, VARA FM (Windows-only fallbacks), then Telnet (last resort, always works).
    /// </summary>
    public static readonly IReadOnlyList<WinlinkTransport> PreferenceOrder = new[]
    {
        WinlinkTransport.Pactor,
        WinlinkTransport.VaraHf,
        WinlinkTransport.VaraFm,
        WinlinkTransport.Telnet,
    };

    /// <summary>VARA HF/FM are Windows-only (VARA is a Windows .exe). Pactor and Telnet run everywhere.</summary>
    public static bool IsWindowsOnly(WinlinkTransport t)
        => t is WinlinkTransport.VaraHf or WinlinkTransport.VaraFm;

    /// <summary>True if this transport owns the PC sound card (VARA) — so IcomRigControl must release its audio features during a live session.</summary>
    public static bool UsesSoundCard(WinlinkTransport t)
        => t is WinlinkTransport.VaraHf or WinlinkTransport.VaraFm;

    public static string DisplayName(WinlinkTransport t) => t switch
    {
        WinlinkTransport.Pactor => "Pactor (SCS modem)",
        WinlinkTransport.VaraHf => "VARA HF",
        WinlinkTransport.VaraFm => "VARA FM",
        WinlinkTransport.Telnet => "Telnet (internet)",
        _ => t.ToString(),
    };

    /// <summary>
    /// The transports that can be offered on this platform, in preference order. On non-Windows
    /// the VARA options are filtered out entirely (so the UI never shows a path that can't run).
    /// </summary>
    public static IReadOnlyList<WinlinkTransport> Available(bool isWindows)
    {
        var list = new List<WinlinkTransport>(PreferenceOrder.Count);
        foreach (var t in PreferenceOrder)
            if (isWindows || !IsWindowsOnly(t))
                list.Add(t);
        return list;
    }

    /// <summary>
    /// The next transport to try after <paramref name="current"/>, stepping down the available
    /// (platform-filtered) preference list and wrapping back to the top. Returns null only if
    /// there are no transports at all (never on a real platform, since Telnet is always available).
    /// </summary>
    public static WinlinkTransport? Next(WinlinkTransport current, bool isWindows)
    {
        var avail = Available(isWindows);
        if (avail.Count == 0) return null;
        int idx = -1;
        for (int i = 0; i < avail.Count; i++)
            if (avail[i] == current) { idx = i; break; }
        // Unknown/unavailable current (e.g. VARA selected then moved to Linux) → start at the top.
        if (idx < 0) return avail[0];
        return avail[(idx + 1) % avail.Count];
    }

    /// <summary>
    /// Pure readiness check: can <paramref name="transport"/> be used given the observed
    /// prerequisites and platform? Returns a plain-language reason when not ready.
    /// </summary>
    public static TransportReadiness CheckReadiness(WinlinkTransport transport, bool isWindows, TransportPrerequisites p)
    {
        if (IsWindowsOnly(transport) && !isWindows)
            return new TransportReadiness(false, $"{DisplayName(transport)} runs on Windows only. Use Pactor or Telnet on this computer.");

        switch (transport)
        {
            case WinlinkTransport.Pactor:
                return p.ScsSerialPortPresent
                    ? new TransportReadiness(true, "SCS Pactor modem port found.")
                    : new TransportReadiness(false, "No SCS Pactor modem serial port detected. Connect the modem and set its port, or choose another transport.");

            case WinlinkTransport.VaraHf:
            case WinlinkTransport.VaraFm:
                return p.VaraRunning
                    ? new TransportReadiness(true, $"{DisplayName(transport)} is running.")
                    : new TransportReadiness(false, $"{DisplayName(transport)} is not running. Start the VARA program first, then connect.");

            case WinlinkTransport.Telnet:
                return p.InternetReachable
                    ? new TransportReadiness(true, "Internet reachable — Telnet is available.")
                    : new TransportReadiness(false, "No internet connection detected. Telnet needs an internet path to a Winlink CMS gateway.");

            default:
                return new TransportReadiness(false, "Unknown transport.");
        }
    }

    /// <summary>
    /// The pure sound-card-arbitration rule: IcomRigControl must release the radio's USB sound
    /// card (stop its own RX decode / Band DVR / remote audio / SSTV, etc.) exactly while a VARA
    /// session is live, because only one program can hold that device. Pactor uses the SCS modem's
    /// own cabling and Telnet uses no audio, so neither ever requires a release.
    /// </summary>
    public static bool ShouldReleaseSoundCard(WinlinkTransport transport, bool patConnected)
        => UsesSoundCard(transport) && patConnected;
}

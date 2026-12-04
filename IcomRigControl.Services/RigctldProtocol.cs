using System.Globalization;
using System.Text;
using IcomRigControl.RigModel;

namespace IcomRigControl.Services;

/// <summary>
/// Pure, testable helpers for the Hamlib NET rigctl protocol that
/// <see cref="RigctldServer"/> speaks: mode-token mapping (Hamlib ↔ our Transceiver
/// mode strings), error-code constants, and the <c>dump_state</c> capability block
/// that a client (WSJT-X, N1MM+, JTDX, fldigi, …) reads on connect.
///
/// Every value here is grounded in the real Hamlib source, not guessed:
///   • <c>RIGCTLD_PROT_VER = 1</c> and the dump_state field order come from
///     <c>tests/rigctl_parse.c</c> (the <c>dump_state()</c> handler).
///   • The <c>RIG_MODE_*</c> bit values (64-bit), <c>RIG_VFO_*</c>, and <c>RIG_PTT_*</c>
///     come from <c>include/hamlib/rig.h</c>.
/// The radio's actual frequency coverage, ham-band TX segments, and model come from
/// our own <see cref="BandPlan"/> — this server is deliberately tailored to the two
/// radios this app supports (IC-7300/MK2 and IC-705), not a generic backend.
/// </summary>
public static class RigctldProtocol
{
    /// The Hamlib NET rigctl default TCP port.
    public const int DefaultPort = 4532;

    /// rigctld protocol version emitted as the first line of dump_state
    /// (RIGCTLD_PROT_VER in tests/rigctl_parse.c).
    public const int ProtocolVersion = 1;

    // ── Hamlib error codes (negative = failure), from the RIG_E* convention in
    //    rig.h. A client only acts on success (0) vs. failure (<0); the exact code
    //    is informational, but we use the semantically correct ones. ───────────────
    public const int RprtOk = 0;
    public const int RprtEinval = -1;     // -RIG_EINVAL: bad argument / unparseable
    public const int RprtEnimpl = -4;     // -RIG_ENIMPL: command not implemented here
    public const int RprtEnavail = -11;   // -RIG_ENAVAIL: not available (e.g. TX inhibited)

    // ── RIG_MODE_* bit values (rmode_t is uint64_t), from rig.h. ──────────────────
    public const ulong ModeAm     = 1UL << 0;   // 0x1
    public const ulong ModeCw     = 1UL << 1;   // 0x2
    public const ulong ModeUsb    = 1UL << 2;   // 0x4
    public const ulong ModeLsb    = 1UL << 3;   // 0x8
    public const ulong ModeRtty   = 1UL << 4;   // 0x10
    public const ulong ModeFm     = 1UL << 5;   // 0x20
    public const ulong ModeCwr    = 1UL << 7;   // 0x80
    public const ulong ModeRttyr  = 1UL << 8;   // 0x100
    public const ulong ModePktLsb = 1UL << 10;  // 0x400
    public const ulong ModePktUsb = 1UL << 11;  // 0x800
    public const ulong ModePktFm  = 1UL << 12;  // 0x1000

    /// Every mode our radios advertise over rigctl (used as the modes bitmask in the
    /// dump_state range/tuning/filter rows). Includes the PKT (data) variants so a
    /// client offers data/FT-style modes.
    public const ulong AllModes =
        ModeAm | ModeCw | ModeUsb | ModeLsb | ModeRtty | ModeFm |
        ModeCwr | ModeRttyr | ModePktLsb | ModePktUsb | ModePktFm;

    // ── RIG_VFO_* (vfo_t), from rig.h: RIG_VFO_N(n) = 1u<<n. ──────────────────────
    public const uint VfoA = 1u << 0;   // 0x1
    public const uint VfoB = 1u << 1;   // 0x2

    // ── RIG_PTT_* (ptt_t), from rig.h. ────────────────────────────────────────────
    public const int PttOff = 0;
    public const int PttOn = 1;

    /// <summary>
    /// Maps a Hamlib mode token (from a <c>M</c>/set_mode command) to this app's
    /// Transceiver mode string, or null if we don't support it. Data/packet variants
    /// collapse to their sideband base (the radio's data sub-mode is set on the radio).
    /// </summary>
    public static string? HamlibToLocalMode(string token) => token.ToUpperInvariant() switch
    {
        "USB" => "USB",
        "LSB" => "LSB",
        "CW" => "CW",
        "CWR" => "CW-R",
        "RTTY" => "RTTY",
        "RTTYR" => "RTTY-R",
        "AM" => "AM",
        "FM" => "FM",
        "PKTUSB" => "USB",
        "PKTLSB" => "LSB",
        "PKTFM" => "FM",
        _ => null,
    };

    /// <summary>
    /// Maps this app's Transceiver mode string to the Hamlib token reported by
    /// <c>m</c>/get_mode. DV (IC-705) has no rigctl token, so we report USB (a client
    /// that controls the 705 over rigctl will not be driving DV).
    /// </summary>
    public static string LocalToHamlibMode(string mode) => mode switch
    {
        "USB" => "USB",
        "LSB" => "LSB",
        "CW" => "CW",
        "CW-R" => "CWR",
        "RTTY" => "RTTY",
        "RTTY-R" => "RTTYR",
        "AM" => "AM",
        "FM" => "FM",
        _ => "USB",
    };

    /// <summary>A sensible default passband (Hz) to report with get_mode for a mode.</summary>
    public static int DefaultPassbandHz(string localMode) => localMode switch
    {
        "CW" or "CW-R" => 500,
        "RTTY" or "RTTY-R" => 350,
        "AM" => 6000,
        "FM" => 15000,
        _ => 2400, // SSB / data
    };

    /// <summary>
    /// Builds the full <c>dump_state</c> response for the given radio. Field order and
    /// terminators match Hamlib's <c>dump_state()</c>: protocol version, model, ITU
    /// region (0), rx_range_list + "0 0 0 0 0 0 0", tx_range_list + same, tuning steps
    /// + "0 0", filters + "0 0", max_rit/xit/ifshift, announces, preamp line, attenuator
    /// line, then the six has_(get|set)_(func|level|parm) masks. Lines are '\n'-terminated.
    /// We stop after the six masks (the classic block every NET-rigctl client expects);
    /// we do not emit the optional chk_vfo "done" extension.
    /// </summary>
    public static string BuildDumpState(RadioModel model)
    {
        var sb = new StringBuilder();
        void Line(string s) => sb.Append(s).Append('\n');

        Line(ProtocolVersion.ToString(CultureInfo.InvariantCulture));
        Line("1");   // rig model (informational; 1 = generic). Clients read ranges/modes, not this.
        Line("0");   // ITU region — Hamlib's dump_state always prints 0 here.

        (long minHz, long maxHz) = BandPlan.CoverageHz(model);
        int maxPowerMw = model == RadioModel.IC705 ? 10_000 : 100_000; // 10 W vs 100 W
        uint vfos = VfoA | VfoB;

        // rx_range_list: one row covering the radio's whole RX span, all modes, no power.
        Line(RangeRow(minHz, maxHz, AllModes, 0, 0, vfos, 0));
        Line(RangeTerminator);

        // tx_range_list: one row per ham band the radio can transmit on (from BandPlan).
        foreach (var band in BandPlan.ForModel(model))
            Line(RangeRow(band.LowHz, band.HighHz, AllModes, 1000, maxPowerMw, vfos, 0));
        Line(RangeTerminator);

        // tuning steps: modes + step(Hz). A few common steps, then the "0 0" terminator.
        foreach (long step in new long[] { 1, 10, 100, 1000 })
            Line($"0x{AllModes:x} {step}");
        Line(ListTerminator);

        // filters: modes + width(Hz). Sensible IF widths grouped by mode family.
        foreach (var (modes, width) in Filters())
            Line($"0x{modes:x} {width}");
        Line(ListTerminator);

        Line("0");   // max_rit
        Line("0");   // max_xit
        Line("0");   // max_ifshift
        Line("0");   // announces
        Line("");    // preamp list (none)
        Line("");    // attenuator list (none)

        // has_get_func / has_set_func / has_get_level / has_set_level / has_get_parm /
        // has_set_parm — we expose none of these over rigctl in this version.
        for (int i = 0; i < 6; i++) Line("0x0");

        return sb.ToString();
    }

    private const string RangeTerminator = "0 0 0 0 0 0 0";
    private const string ListTerminator = "0 0";

    private static string RangeRow(long startHz, long endHz, ulong modes,
        int lowPowerMw, int highPowerMw, uint vfo, uint ant) =>
        $"{startHz} {endHz} 0x{modes:x} {lowPowerMw} {highPowerMw} 0x{vfo:x} 0x{ant:x}";

    private static IEnumerable<(ulong Modes, int WidthHz)> Filters()
    {
        ulong ssb = ModeUsb | ModeLsb | ModePktUsb | ModePktLsb;
        ulong cw = ModeCw | ModeCwr;
        ulong rtty = ModeRtty | ModeRttyr;
        return new (ulong, int)[]
        {
            (ssb, 3000), (ssb, 2400), (ssb, 1800),
            (cw, 1200), (cw, 500), (cw, 250),
            (rtty, 1200), (rtty, 500), (rtty, 350),
            (ModeAm, 9000), (ModeAm, 6000),
            (ModeFm | ModePktFm, 15000), (ModeFm | ModePktFm, 7000),
        };
    }
}

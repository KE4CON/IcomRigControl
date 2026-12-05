using System;
using System.Collections.Generic;
using System.Linq;

namespace IcomRigControl.Services.Satellites;

/// <summary>The kind of transponder a satellite carries.</summary>
public enum SatTransponder
{
    FmVoice,          // single up/down FM channel
    LinearInverting,  // SSB/CW passband, inverting (uplink LSB → downlink USB)
    LinearNonInverting,
    Aprs              // packet/APRS digipeater
}

/// <summary>
/// One amateur satellite's working frequencies and transponder type. Frequencies are the
/// nominal center in Hz (for a linear passband, the middle of the band). Uplink/DownlinkHz
/// are null when that direction is not applicable (e.g. a simplex APRS digipeater uses only
/// DownlinkHz). <see cref="MatchTokens"/> are substrings used to pair the entry with a TLE
/// by its name line.
/// </summary>
public sealed record AmateurSatellite(
    string Name,
    string LongName,
    string[] MatchTokens,
    long? UplinkHz,
    long? DownlinkHz,
    string UplinkMode,
    string DownlinkMode,
    double? UplinkToneHz,
    SatTransponder Transponder,
    string Notes)
{
    public bool IsLinear => Transponder is SatTransponder.LinearInverting or SatTransponder.LinearNonInverting;
    public bool Inverting => Transponder == SatTransponder.LinearInverting;
}

/// <summary>
/// A curated catalog of currently-active amateur satellites that an IC-705 (2 m / 70 cm, HF)
/// can actually work. Frequencies are GROUNDED on AMSAT's live frequency pages
/// (amsat.org/live-fm-satellites, /live-linear-satellites, /live-digipeater-satellites),
/// read 2026-12-05 (pages dated Oct–Nov 2026) — NOT guessed (never-guess rule). Linear-
/// transponder entries store the passband center; the exact passband edges are in Notes.
///
/// Deliberately excluded: QO-100 (geostationary, 2.4/10 GHz — no pass, out of 705 range),
/// CatSat (5.6/10 GHz microwave), and the many 9k6-GMSK digipeaters that need a hardware TNC.
/// The orbital tracking / pass prediction / Doppler all work for any of these given a TLE; the
/// catalog is the set worth presenting for voice/CW/APRS operating on the 705.
/// </summary>
public static class SatelliteCatalog
{
    private const long MHz = 1_000_000L;
    private static long F(double mhz) => (long)Math.Round(mhz * MHz);

    public static readonly IReadOnlyList<AmateurSatellite> All = new[]
    {
        // ---- FM voice ----
        new AmateurSatellite("SO-50", "SaudiSat-1C", new[] { "SO-50", "SAUDISAT" },
            F(145.850), F(436.795), "FM", "FM", 67.0, SatTransponder.FmVoice,
            "Arm the 10-minute timer first: a 2 s carrier with a 74.4 Hz tone. Access tone 67.0 Hz."),
        new AmateurSatellite("AO-91", "RadFxSat (Fox-1B)", new[] { "AO-91", "RADFXSAT" },
            F(435.250), F(145.960), "FM", "FM", null, SatTransponder.FmVoice,
            "Do not use during eclipse (battery)."),
        new AmateurSatellite("ISS (FM repeater)", "International Space Station", new[] { "ISS (ZARYA)", "ISS", "ZARYA" },
            F(145.990), F(437.800), "FM", "FM", 67.0, SatTransponder.FmVoice,
            "Cross-band FM voice repeater. Check AMSAT/ARISS for current status."),
        new AmateurSatellite("PO-101", "Diwata-2", new[] { "PO-101", "DIWATA" },
            F(437.500), F(145.900), "FM", "FM", 141.3, SatTransponder.FmVoice,
            "Activated by schedule; reportedly failing. Uplink tone 141.3 Hz."),
        new AmateurSatellite("AO-123", "ASRTU-1", new[] { "AO-123", "ASRTU" },
            F(145.850), F(435.400), "FM", "FM", 67.0, SatTransponder.FmVoice,
            "Uplink tone 67.0 Hz."),
        new AmateurSatellite("TEVEL-2", "TEVEL-2 constellation", new[] { "TEVEL" },
            F(145.970), F(436.400), "FM", "FM", null, SatTransponder.FmVoice,
            "Constellation of FM transponders sharing these frequencies; beacon 436.400 MHz 9k6 BPSK."),

        // ---- Linear (SSB / CW) — all inverting: uplink LSB, downlink USB ----
        new AmateurSatellite("RS-44", "DOSAAF-85", new[] { "RS-44", "DOSAAF" },
            F(145.965), F(435.640), "LSB", "USB", null, SatTransponder.LinearInverting,
            "Inverting linear. Uplink 145.935–145.995, downlink 435.610–435.670. CW beacon 435.605."),
        new AmateurSatellite("FO-29", "JAS-2", new[] { "FO-29", "JAS-2", "JAS 2" },
            F(145.950), F(435.850), "LSB", "USB", null, SatTransponder.LinearInverting,
            "Inverting linear, active by schedule. Uplink 145.900–146.000, downlink 435.800–435.900."),
        // Celestrak names it "OSCAR 7 (AO-7)"; match on "OSCAR 7" / "(AO-7)" so the bare
        // token "AO-7" cannot shadow "AO-73" (a substring collision caught in testing).
        new AmateurSatellite("AO-7 (Mode B)", "AMSAT-OSCAR 7", new[] { "OSCAR 7", "(AO-7)" },
            F(432.150), F(145.950), "LSB", "USB", null, SatTransponder.LinearInverting,
            "Sunlight only. Inverting U/v. Uplink 432.125–432.175, downlink 145.925–145.975."),
        new AmateurSatellite("AO-73", "FUNcube-1", new[] { "AO-73", "FUNCUBE" },
            F(435.140), F(145.960), "LSB", "USB", null, SatTransponder.LinearInverting,
            "Inverting U/v, transponder on in eclipse. Uplink 435.130–435.150, downlink 145.950–145.970."),
        new AmateurSatellite("JO-97", "JY1SAT", new[] { "JO-97", "JY1SAT" },
            F(435.110), F(145.865), "LSB", "USB", null, SatTransponder.LinearInverting,
            "Inverting U/v. Uplink 435.100–435.120, downlink 145.855–145.875."),
        new AmateurSatellite("TO-108", "CAS-6", new[] { "TO-108", "CAS-6" },
            F(435.280), F(145.925), "LSB", "USB", null, SatTransponder.LinearInverting,
            "Inverting U/v, intermittent (~2 s on / 5 s off). Uplink 435.270–435.290, downlink 145.915–145.935."),

        // ---- APRS / digipeater ----
        new AmateurSatellite("ISS (APRS)", "ISS packet digipeater", new[] { "ISS (ZARYA)", "ISS", "ZARYA" },
            F(145.825), F(145.825), "FM", "FM", null, SatTransponder.Aprs,
            "1k2 AFSK APRS digipeater, simplex 145.825 MHz (via ARISS/RS0ISS)."),
    };

    /// <summary>Find the catalog entry whose match tokens appear in a TLE name line.</summary>
    public static AmateurSatellite? MatchByTleName(string tleName)
    {
        if (string.IsNullOrWhiteSpace(tleName)) return null;
        string upper = tleName.ToUpperInvariant();
        return All.FirstOrDefault(s => s.MatchTokens.Any(t => upper.Contains(t.ToUpperInvariant())));
    }
}

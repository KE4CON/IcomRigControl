using System.Text.Json;

namespace IcomRigControl.Services;

/// <summary>
/// The catalog of known contests. Ships a set of built-in definitions whose rules
/// were each verified against the official source (see each entry's OfficialRulesUrl
/// / RulesVerifiedOn), and — because contest rules change over time — writes them to
/// an EDITABLE JSON file (Documents/IcomRigControl/contests.json) on first run so the
/// operator can correct a rule or add a contest without recompiling. <see cref="Load"/>
/// reads that file, falling back to the built-ins if it is missing or unreadable, so a
/// bad edit never breaks the logger.
///
/// SCORING HONESTY: for contests whose true final score is points × multipliers and
/// both are computable here (RTTY Roundup, 10-Meter, International DX, VHF, Illinois
/// QSO Party) ClaimedScoreValid is true. For contests whose score adds a power/objective
/// multiplier (Field Day, Winter Field Day) or whose per-QSO points depend on
/// continent/band geography this app does not resolve (CQ WW, CQ WPX) it is false, and
/// the UI shows the honest QSO/multiplier tallies plus a note rather than a wrong number.
/// </summary>
public static class ContestCatalog
{
    /// The verified built-in contest rules. This is the seed written to the editable
    /// JSON catalog and the fallback when that file can't be read.
    public static IReadOnlyList<ContestRule> BuiltInRules => _builtIn;

    private static readonly List<ContestRule> _builtIn = new()
    {
        // ── Tier 1: casual / EMCOMM-friendly, all-band ──────────────────────
        new ContestRule
        {
            Name = "ARRL Field Day",
            ExchangeFieldLabels = new() { "Class", "Section" },
            RestrictedBands = new(), // all bands
            PointsByMode = new() { ["PHONE"] = 1, ["DIGITAL"] = 2 },
            DefaultPoints = 1,
            MultiplierStrategy = "ExchangeToken",
            MultiplierScope = "Total",
            MultiplierLabel = "sections",
            DupePerMode = false, // once per band, any mode
            ClaimedScoreValid = false,
            ScoreNote = "final score adds a power multiplier + bonus points",
            OfficialRulesUrl = "https://www.arrl.org/field-day-rules",
            RulesVerifiedOn = "2026-12-03",
            Notes = "Exchange is Class + ARRL/RAC Section, e.g. 3A IL. CW/digital = 2 pts, phone = 1 pt."
        },
        new ContestRule
        {
            Name = "ARRL RTTY Roundup",
            ExchangeFieldLabels = new() { "RST", "State/Prov or Serial#" },
            RestrictedBands = new() { "80M", "40M", "20M", "15M", "10M" },
            PointsByMode = new(),
            DefaultPoints = 1, // flat 1 pt/QSO
            MultiplierStrategy = "ExchangeToken",
            MultiplierScope = "Total",
            MultiplierLabel = "states/provinces/countries",
            DupePerMode = false, // RTTY-only contest
            ClaimedScoreValid = true,
            OfficialRulesUrl = "https://contests.arrl.org/ContestRules/RTTY-RU-Rules.pdf",
            RulesVerifiedOn = "2026-12-03",
            Notes = "W/VE send RST + State/Province; DX send RST + serial. Mult = states + VE provinces + DXCC entities, once total. Score = QSOs x mults."
        },
        new ContestRule
        {
            Name = "ARRL 10-Meter",
            ExchangeFieldLabels = new() { "RST", "State/Prov | Serial | ITU region" },
            RestrictedBands = new() { "10M" },
            PointsByMode = new() { ["PHONE"] = 2, ["DIGITAL"] = 4 }, // phone 2, CW/digital 4
            DefaultPoints = 2,
            MultiplierStrategy = "ExchangeToken",
            MultiplierScope = "PerMode", // mults counted once per mode (phone vs CW/digital)
            MultiplierLabel = "states/countries",
            DupePerMode = true, // once per band per mode
            ClaimedScoreValid = true,
            OfficialRulesUrl = "https://contests.arrl.org/ContestRules/10M-Rules.pdf",
            RulesVerifiedOn = "2026-12-03",
            // Cabrillo contest id per WWROF's published list (wwrof.org/cabrillo). The
            // other contests' ids are sponsor-defined and were not grounded, so they
            // are left blank — the Cabrillo export pre-fills an editable id the
            // operator confirms rather than asserting a guess (never-guess rule).
            CabrilloName = "ARRL-10",
            Notes = "Phone QSO = 2 pts, CW/digital = 4 pts. Mult = US states+DC, VE prov/terr, XE states, DXCC entities, ITU regions, once per mode. Score = points x mults."
        },
        new ContestRule
        {
            Name = "ARRL VHF (Jan/Jun/Sep)",
            ExchangeFieldLabels = new() { "4-char grid (e.g. EN52)" },
            RestrictedBands = new(), // 6M and up; left open so band labels never block logging
            PointsByMode = new(),
            DefaultPoints = 1, // 50/144 MHz = 1 pt (see note for higher bands)
            MultiplierStrategy = "Grid",
            MultiplierScope = "PerBand",
            MultiplierLabel = "grids",
            DupePerMode = false,
            ClaimedScoreValid = false, // QSO points rise by band — can't compute from mode alone
            ScoreNote = "VHF QSO points vary by band (1 pt 50/144 MHz, 2 pts 222/432 MHz, more above)",
            OfficialRulesUrl = "https://contests.arrl.org/ContestRules/JanJunSep-VHF-Rules.pdf",
            RulesVerifiedOn = "2026-12-03",
            Notes = "Exchange is the 4-char Maidenhead grid. Mult = each grid per band. Our radios reach 6M/2M/70CM (70CM = 432 MHz = 2 pts)."
        },
        new ContestRule
        {
            Name = "Winter Field Day",
            ExchangeFieldLabels = new() { "Class/Category", "Section" },
            RestrictedBands = new(),
            PointsByMode = new() { ["PHONE"] = 1, ["DIGITAL"] = 2 },
            DefaultPoints = 1,
            MultiplierStrategy = "ExchangeToken",
            MultiplierScope = "Total",
            MultiplierLabel = "sections",
            DupePerMode = true, // up to 3x per band but once per mode
            ClaimedScoreValid = false,
            ScoreNote = "final score adds power + objective multipliers/bonuses",
            OfficialRulesUrl = "https://winterfieldday.org/",
            RulesVerifiedOn = "2026-12-03",
            Notes = "Phone = 1 pt, CW/digital = 2 pts (FT4/FT8 excluded). Rules change yearly — check the official site."
        },

        // ── Tier 2: DX + home-state ─────────────────────────────────────────
        new ContestRule
        {
            Name = "ARRL International DX",
            ExchangeFieldLabels = new() { "RST", "State/Prov (you send)" },
            RestrictedBands = new() { "160M", "80M", "40M", "20M", "15M", "10M" },
            PointsByMode = new(),
            DefaultPoints = 3, // each QSO = 3 pts
            MultiplierStrategy = "Country",
            MultiplierScope = "PerBand",
            MultiplierLabel = "DXCC entities",
            DupePerMode = false, // once per band
            ClaimedScoreValid = true,
            OfficialRulesUrl = "https://contests.arrl.org/ContestRules/DX-Rules.pdf",
            RulesVerifiedOn = "2026-12-03",
            Notes = "W/VE station: send RST + your state/province; work DX only. Each QSO 3 pts. Mult = DXCC entities (excl. USA/Canada) per band. Score = points x mults."
        },
        new ContestRule
        {
            Name = "Illinois QSO Party",
            ExchangeFieldLabels = new() { "RS(T)", "County (IL) or State/Prov/Country" },
            RestrictedBands = new() { "160M", "80M", "40M", "20M", "15M", "10M", "6M", "2M" },
            PointsByMode = new() { ["PHONE"] = 1, ["DIGITAL"] = 2 },
            DefaultPoints = 1,
            MultiplierStrategy = "ExchangeToken",
            MultiplierScope = "Total",
            MultiplierLabel = "counties/states/countries",
            DupePerMode = true, // once per band and mode
            ClaimedScoreValid = true,
            ScoreNote = "IL station mult = counties + states + provinces + countries (DX entities cap 5; Canada/KH6/KL7 excluded). FT4/FT8 earn no credit.",
            OfficialRulesUrl = "https://w9awe.org/ilqp/",
            RulesVerifiedOn = "2026-12-03",
            Notes = "Home-state party for an Illinois station (KE4CON). IL send RS/T + county; others send RS/T + state/prov/country. Phone 1 pt, CW/digital 2 pts. Score = points x mults (approx; see ScoreNote)."
        },

        // ── Tier 3: the two biggest DX contests ─────────────────────────────
        new ContestRule
        {
            Name = "CQ WW DX",
            ExchangeFieldLabels = new() { "RST", "CQ Zone (US = 3/4/5)" },
            RestrictedBands = new() { "160M", "80M", "40M", "20M", "15M", "10M" },
            PointsByMode = new(),
            DefaultPoints = 0, // per-QSO points depend on continent — not computed here
            MultiplierStrategy = "ZoneAndCountry",
            MultiplierScope = "PerBand",
            MultiplierLabel = "zones+countries",
            DupePerMode = false,
            ClaimedScoreValid = false,
            ScoreNote = "per-QSO points depend on continent (0/1/2/3) — use official rules or N1MM+ for the claimed score",
            OfficialRulesUrl = "https://cqww.com/rules/",
            RulesVerifiedOn = "2026-12-03",
            Notes = "Exchange RST + CQ zone. Mult = zones + countries per band. Final score = points x (zones + countries), but points need per-QSO geography."
        },
        new ContestRule
        {
            Name = "CQ WPX",
            ExchangeFieldLabels = new() { "RST", "Serial#" },
            RestrictedBands = new() { "160M", "80M", "40M", "20M", "15M", "10M" },
            PointsByMode = new(),
            DefaultPoints = 0, // per-QSO points depend on continent + band — not computed here
            MultiplierStrategy = "Prefix",
            MultiplierScope = "Total",
            MultiplierLabel = "prefixes",
            DupePerMode = false,
            ClaimedScoreValid = false,
            ScoreNote = "per-QSO points depend on continent + band (1-6) — use official rules or N1MM+ for the claimed score",
            OfficialRulesUrl = "https://cqwpx.com/rules/",
            RulesVerifiedOn = "2026-12-03",
            Notes = "Exchange RST + serial. Mult = distinct WPX prefixes (counted here), once total. Final score = points x prefixes, but points need per-QSO geography."
        },
    };

    // Back-compat singletons for existing callers/tests that reference the first two
    // contests directly. Built from the verified built-in rules.
    public static readonly ContestDefinition FieldDay = FindBuiltIn("ARRL Field Day");
    public static readonly ContestDefinition RttyRoundup = FindBuiltIn("ARRL RTTY Roundup");

    private static ContestDefinition FindBuiltIn(string name) =>
        _builtIn.First(r => r.Name == name).ToDefinition();

    /// The editable catalog file path (Documents/IcomRigControl/contests.json).
    public static string DefaultCatalogPath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
        "IcomRigControl", "contests.json");

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true
    };

    /// Loads the contest definitions: seeds the editable JSON file from the built-ins
    /// if it doesn't exist, then reads it. Any failure (missing, unreadable, invalid,
    /// or empty after parse) falls back to the built-in rules so the logger always has
    /// a usable catalog. Pass an explicit path in tests; production uses the default.
    public static List<ContestDefinition> Load(string? path = null)
    {
        path ??= DefaultCatalogPath;
        try
        {
            if (!File.Exists(path))
                TrySeed(path);

            var json = File.ReadAllText(path);
            var rules = JsonSerializer.Deserialize<List<ContestRule>>(json, JsonOptions);
            if (rules is { Count: > 0 })
                return rules.Select(r => r.ToDefinition()).ToList();
        }
        catch
        {
            // fall through to built-ins
        }

        return _builtIn.Select(r => r.ToDefinition()).ToList();
    }

    /// Writes the built-in rules to the catalog path (creating the folder) plus a
    /// short README explaining how to edit it. Never throws.
    private static void TrySeed(string path)
    {
        try
        {
            var dir = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);

            File.WriteAllText(path, JsonSerializer.Serialize(_builtIn, JsonOptions));

            if (!string.IsNullOrEmpty(dir))
                File.WriteAllText(Path.Combine(dir, "contests.README.txt"), ReadmeText);
        }
        catch
        {
            // seeding is best-effort; Load() still falls back to built-ins
        }
    }

    private const string ReadmeText =
@"IcomRigControl — editable contest catalog (contests.json)
=========================================================

This file holds the contest rules the QSO Logger's Contesting panel uses. It is
plain JSON: open it in any text editor (Notepad is fine), change the values, save,
and restart IcomRigControl. If the file is ever invalid, the app quietly falls back
to its built-in copy, so a mistake can't break the logger — delete the file to get
a fresh copy, or fix the JSON and restart.

Each contest is one { ... } block. Fields:

  name                 Name shown in the contest picker.
  exchangeFieldLabels  Hints for what to send/receive, e.g. [""Class"",""Section""].
  restrictedBands      Bands allowed; [] means all bands. e.g. [""80M"",""40M"",""20M""].
  pointsByMode         Points per QSO by mode or by ""PHONE""/""DIGITAL"",
                       e.g. { ""PHONE"": 2, ""CW"": 4, ""DIGITAL"": 4 }.
  defaultPoints        Points for any mode not listed in pointsByMode.
  multiplierStrategy   None | ExchangeToken | Grid | ZoneAndCountry | Country | Prefix.
  multiplierScope      Total | PerBand | PerMode.
  multiplierLabel      Plain word for the multipliers (""sections"", ""grids"", ...).
  dupePerMode          true  = work a station once per band AND per mode;
                       false = once per band regardless of mode.
  claimedScoreValid    true only when the real score is simply points x multipliers.
                       Leave false for contests with a power/objective multiplier
                       (Field Day) or geography-based per-QSO points (CQ WW/WPX):
                       the app then shows QSO + multiplier tallies plus scoreNote
                       instead of a misleading number.
  scoreNote            One-line caveat shown when claimedScoreValid is false.
  officialRulesUrl     Link to the current official rules (the ""View official
                       rules"" button opens it).
  rulesVerifiedOn      YYYY-MM-DD you last checked these values. Update it when you edit.
  cabrilloName         The contest's Cabrillo CONTEST: id for log submission (e.g.
                       ""ARRL-10"", ""CQ-WW-CW""). Sponsor-defined and NOT part of the
                       Cabrillo spec, so most are left blank; the Cabrillo export lets
                       you type/confirm the id before saving. Fill this in to have it
                       pre-filled next time.
  notes                Free text for you; the app ignores it.

To ADD a contest, copy an existing block, change the values, and add a comma
between blocks. To REMOVE one, delete its block. Keep the file a valid JSON array
(it starts with [ and ends with ]).

Rules change year to year — always confirm against officialRulesUrl before a contest.
";
}

namespace IcomRigControl.Services;

/// <summary>
/// Describes the rules for a single contest: exchange field labels, valid
/// bands/modes, scoring logic, and how multipliers are counted. Instances are
/// built from a <see cref="ContestRule"/> (the editable JSON catalog) by
/// <see cref="ContestCatalog"/>; the runtime object carries a compiled
/// PointsForMode delegate plus the multiplier/scoring metadata.
/// </summary>
public class ContestDefinition
{
    public required string Name { get; init; }
    public required List<string> ExchangeFieldLabels { get; init; }

    /// Empty list means no restriction — all bands allowed.
    public List<string> RestrictedBands { get; init; } = new();

    /// Points awarded per QSO based on mode. Digital modes (CW, FT8, etc.)
    /// commonly score higher than phone in ARRL-style contests.
    public required Func<string, int> PointsForMode { get; init; }

    // ── Multiplier / scoring metadata (added for the expanded catalog) ──────

    /// How this contest counts multipliers (sections, grids, prefixes, …).
    public MultiplierStrategy MultiplierStrategy { get; init; } = MultiplierStrategy.ExchangeToken;

    /// Whether multipliers count once overall, per band, or per mode.
    public MultiplierScope MultiplierScope { get; init; } = MultiplierScope.Total;

    /// Plain-language label for this contest's multipliers (e.g. "sections",
    /// "grids", "prefixes", "states/countries") — shown in the score readout.
    public string MultiplierLabel { get; init; } = "multipliers";

    /// True only when the real contest score IS (total QSO points) × (multipliers)
    /// AND both are computable here. False for contests whose final score adds a
    /// power multiplier or bonuses (Field Day, Winter Field Day) or whose per-QSO
    /// points depend on continent/band geography we don't resolve (CQ WW, CQ WPX):
    /// for those the UI shows the honest QSO/multiplier tallies plus a note instead
    /// of a fabricated claimed score.
    public bool ClaimedScoreValid { get; init; }

    /// Optional one-line caveat appended to the score readout when a full claimed
    /// score can't be computed (e.g. "final score adds power multiplier + bonuses").
    public string ScoreNote { get; init; } = "";

    /// Link to the official rules, so the operator can verify the current year's
    /// rules (which change over time). Shown as a "View official rules" button.
    public string OfficialRulesUrl { get; init; } = "";

    /// The date these built-in rules were last checked against the official source
    /// (YYYY-MM-DD), shown as "Rules verified &lt;date&gt;" so stale rules are obvious.
    public string RulesVerifiedOn { get; init; } = "";

    /// The contest's Cabrillo CONTEST: identifier for log submission. These are
    /// SPONSOR-defined and explicitly NOT part of the Cabrillo spec, so this is only
    /// filled where it has been grounded against an authoritative source; left empty
    /// otherwise. The Cabrillo export pre-fills an editable contest-ID box from this
    /// (or a sanitized fallback derived from the name) that the operator confirms
    /// before submitting — the app never silently asserts a guessed identifier.
    public string CabrilloName { get; init; } = "";

    /// When true, a contact counts as a duplicate only if the same station was
    /// already worked on the same band AND the same mode-family (phone vs digital);
    /// when false, same call + same band is a dupe regardless of mode (Field Day).
    public bool DupePerMode { get; init; }

    /// Determines whether a proposed QSO (callsign/band/mode) is a duplicate
    /// of an already-logged contact under this contest's dupe rules.
    public bool IsDuplicate(IEnumerable<QsoRecord> existingQsos, string callsign, string band, string mode)
    {
        string normalizedCall = callsign.ToUpperInvariant();
        return existingQsos.Any(q =>
            q.Callsign.Equals(normalizedCall, StringComparison.OrdinalIgnoreCase) &&
            q.Band.Equals(band, StringComparison.OrdinalIgnoreCase) &&
            (!DupePerMode || IsSameModeFamily(q.Mode, mode)));
    }

    /// Phone vs digital grouping for dupe checks: all phone modes count as one
    /// family, all data/CW modes as another, so working a station on SSB then CW
    /// on the same band is two QSOs where the rules allow it.
    private static bool IsSameModeFamily(string a, string b) => IsPhone(a) == IsPhone(b);

    private static bool IsPhone(string mode) => mode.ToUpperInvariant() switch
    {
        "USB" or "LSB" or "AM" or "FM" or "SSB" or "PHONE" or "DV" => true,
        _ => false
    };
}

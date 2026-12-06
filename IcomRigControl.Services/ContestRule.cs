namespace IcomRigControl.Services;

/// <summary>
/// The editable, JSON-serializable description of one contest — the on-disk form
/// of a <see cref="ContestDefinition"/>. The whole catalog is written to
/// Documents/IcomRigControl/contests.json on first run; the operator can edit that
/// file by hand to correct a rule or add a contest as rules change over time. Every
/// field has a plain name and a plain value so it is easy to edit; an invalid file
/// falls back to the built-in defaults rather than breaking the logger.
///
/// Field guide (also mirrored in the generated contests.README.txt):
///   name                 Display name in the contest picker.
///   exchangeFieldLabels  Hints shown for what to send/receive, e.g. ["Class","Section"].
///   restrictedBands      Bands allowed; empty = all bands. e.g. ["80M","40M","20M","15M","10M"].
///   pointsByMode         Points per QSO keyed by mode or by "PHONE"/"DIGITAL".
///                        e.g. {"PHONE":2,"CW":4,"DIGITAL":4}. Unlisted modes use defaultPoints.
///   defaultPoints        Points for any mode not named in pointsByMode.
///   multiplierStrategy   One of: None, ExchangeToken, Grid, ZoneAndCountry, Prefix.
///   multiplierScope      One of: Total, PerBand, PerMode.
///   multiplierLabel      Plain word for the multipliers, e.g. "sections","grids","prefixes".
///   dupePerMode          true = a station may be worked once per band per mode; false = once per band.
///   claimedScoreValid    true only when the real score is points × multipliers (see note).
///   scoreNote            Caveat shown when claimedScoreValid is false.
///   officialRulesUrl     Link to the current official rules.
///   rulesVerifiedOn      YYYY-MM-DD these values were last checked against the official rules.
///   notes                Free-text note for the human editor; ignored by the app.
/// </summary>
public class ContestRule
{
    public string Name { get; set; } = "";
    public List<string> ExchangeFieldLabels { get; set; } = new();
    public List<string> RestrictedBands { get; set; } = new();
    public Dictionary<string, int> PointsByMode { get; set; } = new();
    public int DefaultPoints { get; set; } = 1;
    public string MultiplierStrategy { get; set; } = "ExchangeToken";
    public string MultiplierScope { get; set; } = "Total";
    public string MultiplierLabel { get; set; } = "multipliers";
    public bool DupePerMode { get; set; }
    public bool ClaimedScoreValid { get; set; }
    public string ScoreNote { get; set; } = "";
    public string OfficialRulesUrl { get; set; } = "";
    public string RulesVerifiedOn { get; set; } = "";
    public string CabrilloName { get; set; } = "";
    public string Notes { get; set; } = "";

    /// Points for a mode: an explicit per-mode entry wins; otherwise the broad
    /// "PHONE"/"DIGITAL" bucket if present; otherwise defaultPoints.
    public int PointsForMode(string mode)
    {
        string m = (mode ?? "").ToUpperInvariant();
        if (PointsByMode.TryGetValue(m, out int p)) return p;

        string bucket = IsDigital(m) ? "DIGITAL" : "PHONE";
        if (PointsByMode.TryGetValue(bucket, out int bp)) return bp;

        return DefaultPoints;
    }

    private static bool IsDigital(string mode) => mode switch
    {
        "CW" or "RTTY" or "FT8" or "FT4" or "PSK31" or "PSK" or "JS8" or "DIGITAL" or "DATA" or "MFSK" => true,
        _ => false
    };

    /// Builds the runtime ContestDefinition (with a compiled PointsForMode delegate
    /// and parsed enums). Unknown enum text falls back to a safe default.
    public ContestDefinition ToDefinition() => new()
    {
        Name = Name,
        ExchangeFieldLabels = ExchangeFieldLabels.Count > 0 ? ExchangeFieldLabels : new() { "Exchange" },
        RestrictedBands = RestrictedBands,
        PointsForMode = PointsForMode,
        MultiplierStrategy = ParseEnum(MultiplierStrategy, Services.MultiplierStrategy.ExchangeToken),
        MultiplierScope = ParseEnum(MultiplierScope, Services.MultiplierScope.Total),
        MultiplierLabel = string.IsNullOrWhiteSpace(MultiplierLabel) ? "multipliers" : MultiplierLabel,
        ClaimedScoreValid = ClaimedScoreValid,
        ScoreNote = ScoreNote,
        OfficialRulesUrl = OfficialRulesUrl,
        RulesVerifiedOn = RulesVerifiedOn,
        CabrilloName = CabrilloName,
        DupePerMode = DupePerMode
    };

    private static TEnum ParseEnum<TEnum>(string? value, TEnum fallback) where TEnum : struct =>
        Enum.TryParse<TEnum>(value, ignoreCase: true, out var parsed) ? parsed : fallback;
}

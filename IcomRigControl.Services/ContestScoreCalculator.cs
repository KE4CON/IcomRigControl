namespace IcomRigControl.Services;

/// <summary>
/// The result of scoring a contest log: QSO count, total QSO points, the set of
/// distinct multipliers worked, and — when the contest's real formula is simply
/// points × multipliers and both are computable — a claimed score. When a claimed
/// score can't be computed honestly (power/objective multipliers, or per-QSO
/// points that depend on continent/band geography), ClaimedScore is null and
/// ScoreNote explains why.
/// </summary>
public record ContestScoreResult(
    int TotalPoints,
    int QsoCount,
    HashSet<string> Multipliers,
    string MultiplierLabel,
    int? ClaimedScore,
    string ScoreNote
);

/// <summary>
/// Computes a running score for a contest log from a ContestDefinition. Handles
/// points-per-mode plus several multiplier strategies (sections/states, grids,
/// zones+countries, WPX prefixes) and scopes (total, per band, per mode). Where a
/// contest's true final score is points × multipliers (RTTY Roundup, 10-Meter,
/// International DX, VHF, Illinois QSO Party) it reports a claimed score; where it
/// is not (Field Day, Winter Field Day, CQ WW, CQ WPX) it reports the honest
/// QSO/multiplier tallies and a note rather than a misleading number.
/// </summary>
public static class ContestScoreCalculator
{
    public static ContestScoreResult CalculateScore(ContestDefinition contest, IEnumerable<QsoRecord> qsos)
    {
        int totalPoints = 0;
        int qsoCount = 0;
        var multipliers = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var qso in qsos)
        {
            totalPoints += contest.PointsForMode(qso.Mode);
            qsoCount++;

            foreach (var scopedKey in ScopedMultiplierKeys(contest, qso))
                multipliers.Add(scopedKey);
        }

        int? claimedScore = contest.ClaimedScoreValid
            ? totalPoints * multipliers.Count
            : null;

        return new ContestScoreResult(
            totalPoints, qsoCount, multipliers, contest.MultiplierLabel, claimedScore, contest.ScoreNote);
    }

    /// <summary>
    /// The SCOPED, non-blank multiplier keys a single QSO contributes under a contest's
    /// strategy and scope — the exact keys <see cref="CalculateScore"/> counts. Public so
    /// the logger can answer "would working this station be a NEW multiplier?" live, using
    /// the identical logic that scores the finished log (never a separate, drifting copy).
    /// </summary>
    public static IEnumerable<string> ScopedMultiplierKeys(ContestDefinition contest, QsoRecord qso)
    {
        foreach (var key in MultiplierKeys(contest.MultiplierStrategy, qso))
        {
            if (string.IsNullOrWhiteSpace(key)) continue;
            yield return ScopeKey(contest.MultiplierScope, qso, key);
        }
    }

    /// <summary>
    /// True when a prospective QSO (callsign/band/mode/received-exchange, already captured
    /// on <paramref name="prospective"/>) would bring in at least one multiplier key not
    /// present anywhere in <paramref name="existingQsos"/>. False when the contest has no
    /// multipliers or the QSO adds none. Used for the live "★ new multiplier" indicator.
    /// </summary>
    public static bool WouldBeNewMultiplier(
        ContestDefinition contest, IEnumerable<QsoRecord> existingQsos, QsoRecord prospective)
    {
        var worked = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var qso in existingQsos)
            foreach (var key in ScopedMultiplierKeys(contest, qso))
                worked.Add(key);

        foreach (var key in ScopedMultiplierKeys(contest, prospective))
            if (!worked.Contains(key)) return true;
        return false;
    }

    /// The raw (unscoped) multiplier keys a single QSO contributes under a strategy.
    private static IEnumerable<string> MultiplierKeys(MultiplierStrategy strategy, QsoRecord qso)
    {
        switch (strategy)
        {
            case MultiplierStrategy.None:
                yield break;

            case MultiplierStrategy.ExchangeToken:
            {
                string? token = LastToken(qso.ContestExchangeReceived);
                yield return token ?? (qso.State ?? "");
                break;
            }

            case MultiplierStrategy.Grid:
            {
                yield return GridFrom(qso.ContestExchangeReceived) ?? Grid4(qso.GridSquare) ?? "";
                break;
            }

            case MultiplierStrategy.ZoneAndCountry:
            {
                string? zone = FirstNumber(qso.ContestExchangeReceived);
                if (!string.IsNullOrEmpty(zone)) yield return "Z:" + zone;
                string entity = DxccResolver.Resolve(qso.Callsign);
                if (!string.IsNullOrEmpty(entity) && entity != "Unknown") yield return "C:" + entity;
                break;
            }

            case MultiplierStrategy.Country:
            {
                string entity = DxccResolver.Resolve(qso.Callsign);
                if (entity is not ("Unknown" or "United States" or "Canada"))
                    yield return entity;
                break;
            }

            case MultiplierStrategy.Prefix:
            {
                yield return WpxPrefix.Of(qso.Callsign);
                break;
            }
        }
    }

    /// Prefixes a raw key with band or mode so distinct-counting respects the scope.
    private static string ScopeKey(MultiplierScope scope, QsoRecord qso, string key) => scope switch
    {
        MultiplierScope.PerBand => qso.Band + "|" + key,
        MultiplierScope.PerMode => ModeFamily(qso.Mode) + "|" + key,
        _ => key
    };

    /// The last whitespace-separated token of an exchange ("3A IL" → "IL",
    /// "599 IL COOK" → "COOK"). Returns null for an empty exchange.
    private static string? LastToken(string? exchangeReceived)
    {
        if (string.IsNullOrWhiteSpace(exchangeReceived)) return null;
        var parts = exchangeReceived.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return parts.Length > 0 ? parts[^1] : null;
    }

    /// The first run of digits in an exchange (the CQ zone in "59 05" → "05").
    private static string? FirstNumber(string? exchangeReceived)
    {
        if (string.IsNullOrWhiteSpace(exchangeReceived)) return null;
        var token = exchangeReceived.Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .FirstOrDefault(t => t.All(char.IsDigit) && t.Length <= 3 && t != "59" && t != "599");
        return token;
    }

    /// A 4-character Maidenhead grid found as a standalone token in an exchange.
    private static string? GridFrom(string? exchangeReceived)
    {
        if (string.IsNullOrWhiteSpace(exchangeReceived)) return null;
        foreach (var t in exchangeReceived.Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            string? g = Grid4(t);
            if (g != null) return g;
        }
        return null;
    }

    /// Normalizes a token to a 4-character grid (two letters, two digits) or null.
    private static string? Grid4(string? token)
    {
        if (string.IsNullOrWhiteSpace(token) || token.Length < 4) return null;
        string g = token.Trim().ToUpperInvariant();
        if (char.IsLetter(g[0]) && char.IsLetter(g[1]) && char.IsDigit(g[2]) && char.IsDigit(g[3]))
            return g[..4];
        return null;
    }

    private static string ModeFamily(string mode) => mode.ToUpperInvariant() switch
    {
        "USB" or "LSB" or "AM" or "FM" or "SSB" or "PHONE" or "DV" => "PH",
        _ => "DIG"
    };
}

using System;
using System.Linq;
using IcomRigControl.Services;
using Xunit;

namespace IcomRigControl.Tests;

public class ContestMacroExpanderTests
{
    private static readonly ContestMacroContext Ctx = new(
        MyCall: "ke4con", TheirCall: "w1aw", RstSent: "599",
        SerialSent: "7", ExchangeSent: "IL", TheirName: "Hiram");

    [Fact]
    public void Expands_AllKnownPlaceholders()
    {
        Assert.Equal("KE4CON", ContestMacroExpander.Expand("[MYCALL]", Ctx));
        Assert.Equal("W1AW", ContestMacroExpander.Expand("[CALL]", Ctx));
        Assert.Equal("599", ContestMacroExpander.Expand("[RST]", Ctx));
        Assert.Equal("IL", ContestMacroExpander.Expand("[EXCH]", Ctx));
        Assert.Equal("Hiram", ContestMacroExpander.Expand("[NAME]", Ctx));
    }

    [Fact]
    public void Serial_IsZeroPaddedTo3_ButNrIsRaw()
    {
        Assert.Equal("007", ContestMacroExpander.Expand("[SERIAL]", Ctx));
        Assert.Equal("7", ContestMacroExpander.Expand("[NR]", Ctx));
    }

    [Fact]
    public void PlaceholdersAreCaseInsensitive_AndCombineInRealMacro()
    {
        string macro = "[call] de [mycall] [call] 599 [serial] [serial] k";
        Assert.Equal("W1AW de KE4CON W1AW 599 007 007 k",
            ContestMacroExpander.Expand(macro, Ctx));
    }

    [Fact]
    public void UnknownPlaceholder_IsLeftExactlyAsTyped()
    {
        // A typo must stay visible, not be silently deleted.
        Assert.Equal("[CAL] here", ContestMacroExpander.Expand("[CAL] here", Ctx));
    }

    [Fact]
    public void MissingContextValues_ExpandToEmpty_NeverThrow()
    {
        var empty = new ContestMacroContext();
        Assert.Equal(" de  ", ContestMacroExpander.Expand("[call] de [mycall] ", empty));
        Assert.Equal("", ContestMacroExpander.Expand(null, empty));
    }

    [Fact]
    public void NonNumericSerial_PassesThroughUnpadded()
    {
        var ctx = Ctx with { SerialSent = "ABC" };
        Assert.Equal("ABC", ContestMacroExpander.Expand("[SERIAL]", ctx));
    }
}

public class SuperCheckPartialTests
{
    private static readonly string[] Calls =
        { "W1AW", "K1ABC", "W1AWX", "KE4CON", "N1AW", "W1AWY", "AA1AW" };

    [Fact]
    public void ShortFragment_ReturnsNothing()
    {
        Assert.Empty(SuperCheckPartial.Match("W", Calls));
        Assert.Empty(SuperCheckPartial.Match("", Calls));
        Assert.Empty(SuperCheckPartial.Match(null, Calls));
    }

    [Fact]
    public void ExactMatchRanksFirst_ThenPrefix_ShorterThenAlpha()
    {
        // "W1AW" (exact) first, then the prefix matches W1AWX / W1AWY (equal length →
        // alphabetical). AA1AW / N1AW do NOT contain "W1AW", so they are excluded.
        var result = SuperCheckPartial.Match("W1AW", Calls);
        Assert.Equal(new[] { "W1AW", "W1AWX", "W1AWY" }, result.ToArray());
    }

    [Fact]
    public void SubstringMatchRanksAfterPrefix()
    {
        // "AW" appears at the start of some calls and mid-string in others; prefix
        // matches rank ahead of substring-only matches, shorter first within a rank.
        var cands = new[] { "AW1X", "W1AW", "K9AWX" };
        var result = SuperCheckPartial.Match("AW", cands);
        // "AW1X" starts with AW (rank 1, len 4); "W1AW" has AW at index 2 (rank 2,
        // len 4); "K9AWX" has AW at index 2 (rank 2, len 5).
        Assert.Equal(new[] { "AW1X", "W1AW", "K9AWX" }, result.ToArray());
    }

    [Fact]
    public void IsCaseInsensitive_AndDeduplicates()
    {
        var result = SuperCheckPartial.Match("ke4", new[] { "ke4con", "KE4CON", "Ke4Con" });
        Assert.Equal(new[] { "KE4CON" }, result.ToArray());
    }

    [Fact]
    public void RespectsMaxResults()
    {
        var many = Enumerable.Range(0, 50).Select(i => $"W1AW{i:D2}");
        Assert.Equal(5, SuperCheckPartial.Match("W1AW", many, max: 5).Count);
    }
}

public class MasterScpStoreTests
{
    [Fact]
    public void Parse_UppercasesTrimsDedups_AndSkipsCommentsAndBlanks()
    {
        string text = "# comment\n// another\nw1aw\n K1ABC \n\nW1AW\nke4con\n";
        var calls = MasterScpStore.Parse(text);
        Assert.Equal(new[] { "W1AW", "K1ABC", "KE4CON" }, calls.ToArray());
    }

    [Fact]
    public void Parse_Empty_ReturnsEmpty_NeverThrows()
    {
        Assert.Empty(MasterScpStore.Parse(""));
        Assert.Empty(MasterScpStore.Parse("   \n\n#only comments\n"));
    }

    [Fact]
    public void ImportThenLoad_RoundTripsThroughCache()
    {
        string dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(),
            "IcomRigControlTests", Guid.NewGuid().ToString("N"));
        System.IO.Directory.CreateDirectory(dir);
        string src = System.IO.Path.Combine(dir, "src.scp");
        string cache = System.IO.Path.Combine(dir, "MASTER.SCP");
        System.IO.File.WriteAllText(src, "W1AW\nK1ABC\nKE4CON\n");

        var store = new MasterScpStore(cache);
        var result = store.Import(src);

        Assert.True(result.Success);
        Assert.Equal(3, result.CallCount);
        Assert.True(store.HasCachedFile);
        Assert.Contains("KE4CON", store.Calls);

        // A fresh store over the same cache reloads it.
        var reopened = new MasterScpStore(cache);
        Assert.True(reopened.LoadCachedIfPresent().Success);
        Assert.Equal(3, reopened.Calls.Count);

        System.IO.Directory.Delete(dir, recursive: true);
    }
}

public class ContestNewMultiplierTests
{
    private static QsoRecord Qso(string call, string band, string mode, string? exchRcvd = null, string? state = null)
        => new(call, 14.0, band, mode, DateTime.UtcNow, "599", "599",
            ContestExchangeReceived: exchRcvd, State: state);

    // A simple section/state-token contest (like RTTY Roundup / state QSO parties):
    // the last exchange token is the multiplier, counted once overall.
    private static ContestDefinition SectionContest() => new()
    {
        Name = "Test RU",
        ExchangeFieldLabels = new() { "State/Prov/Serial" },
        PointsForMode = _ => 1,
        MultiplierStrategy = MultiplierStrategy.ExchangeToken,
        MultiplierScope = MultiplierScope.Total,
        MultiplierLabel = "states",
        ClaimedScoreValid = true,
    };

    [Fact]
    public void NewExchangeToken_IsANewMultiplier()
    {
        var contest = SectionContest();
        var existing = new[] { Qso("W1AW", "20M", "RTTY", "IL") };
        Assert.True(ContestScoreCalculator.WouldBeNewMultiplier(contest, existing, Qso("K5ZD", "20M", "RTTY", "TX")));
    }

    [Fact]
    public void AlreadyWorkedExchangeToken_IsNotANewMultiplier()
    {
        var contest = SectionContest();
        var existing = new[] { Qso("W1AW", "20M", "RTTY", "IL") };
        // Different station, same section already worked → not a new multiplier.
        Assert.False(ContestScoreCalculator.WouldBeNewMultiplier(contest, existing, Qso("K9XYZ", "20M", "RTTY", "IL")));
    }

    [Fact]
    public void ScopedKeys_MatchWhatCalculateScoreCounts()
    {
        var contest = SectionContest();
        var qsos = new[]
        {
            Qso("W1AW", "20M", "RTTY", "IL"),
            Qso("K9XYZ", "20M", "RTTY", "IL"),
            Qso("K5ZD", "20M", "RTTY", "TX"),
        };
        var result = ContestScoreCalculator.CalculateScore(contest, qsos);
        // Two distinct sections (IL, TX) — exactly the distinct scoped keys.
        var distinct = qsos.SelectMany(q => ContestScoreCalculator.ScopedMultiplierKeys(contest, q))
                           .Distinct(StringComparer.OrdinalIgnoreCase).Count();
        Assert.Equal(result.Multipliers.Count, distinct);
        Assert.Equal(2, result.Multipliers.Count);
    }
}

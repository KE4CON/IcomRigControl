using IcomRigControl.Services;
using Xunit;

namespace IcomRigControl.Tests;

// DxccResolver.LoadedCty is a process-wide static. Any test that sets it must not run
// in parallel with a test that assumes the built-in curated table (LoadedCty == null),
// or it would see the other's country file. This collection serializes every such test.
[CollectionDefinition("DxccGlobal", DisableParallelization = true)]
public class DxccGlobalCollection { }

[Collection("DxccGlobal")]
public class DxccResolverTests
{
    [Theory]
    [InlineData("W1AW", "United States")]
    [InlineData("K5XYZ", "United States")]
    [InlineData("KH6ABC", "Hawaii")]        // longer prefix beats generic "K"
    [InlineData("KL7AA", "Alaska")]
    [InlineData("KP4XY", "Puerto Rico")]
    [InlineData("G3ABC", "England")]
    [InlineData("GM4XYZ", "Scotland")]      // GM beats G
    [InlineData("DL1ABC", "Germany")]
    [InlineData("JA1XYZ", "Japan")]
    [InlineData("VK2DEF", "Australia")]
    [InlineData("ZL1AB", "New Zealand")]
    public void Resolve_KnownCalls(string call, string entity) =>
        Assert.Equal(entity, DxccResolver.Resolve(call));

    [Fact]
    public void Resolve_UnknownPrefix_IsUnknown() =>
        Assert.Equal("Unknown", DxccResolver.Resolve("QZ9ZZ"));

    [Theory]
    // Portable calls: the entity comes from the LOCATION side, not the base call.
    // Before the fix the side-selection ternary was a no-op that always kept the base
    // call, so "W1AW/KH6" wrongly resolved to United States instead of Hawaii.
    [InlineData("W1AW/KH6", "Hawaii")]      // US op operating in Hawaii
    [InlineData("F/W1AW", "France")]         // US op operating in France (prefix side)
    [InlineData("W1AW/P", "United States")]  // portable qualifier — entity unchanged
    [InlineData("W1AW/7", "United States")]  // call-area digit — entity unchanged
    [InlineData("K1ABC/VE7", "Canada")]      // US op operating in Canada
    public void Resolve_PortableCalls(string call, string entity) =>
        Assert.Equal(entity, DxccResolver.Resolve(call));

    [Theory]
    // KG4 + exactly 2 chars is Guantanamo Bay; KG4 + 3 chars is ordinary mainland US.
    [InlineData("KG4AA", "Guantanamo Bay")]
    [InlineData("KG4ABC", "United States")]
    public void Resolve_Kg4_IsGuantanamoOnlyForTwoCharSuffix(string call, string entity) =>
        Assert.Equal(entity, DxccResolver.Resolve(call));
}

[Collection("DxccGlobal")]
public class AwardTrackerTests
{
    [Fact]
    public void CountsDistinctEntitiesAndGrids_AndFindsNewOnes()
    {
        var worked = new[]
        {
            new WorkedContact("W1AW", "20M", "FN31"),
            new WorkedContact("K5XYZ", "40M", "EM12"),   // also United States
            new WorkedContact("DL1ABC", "20M", "JO31"),
            new WorkedContact("JA1XYZ", "15M", null),
        };
        var t = new AwardTracker(worked);

        Assert.Equal(3, t.EntityCount);   // US, Germany, Japan (US counted once)
        Assert.Equal(3, t.GridCount);     // FN31, EM12, JO31

        Assert.False(t.IsNewEntity("N6AA"));   // United States — worked
        Assert.True(t.IsNewEntity("VK2DEF"));  // Australia — not worked -> new one
        Assert.False(t.IsNewEntity("QZ9ZZ"));  // Unknown entity is never flagged "new"
    }

    [Fact]
    public void CountsOnlyValidUsStates_ForWas()
    {
        var worked = new[]
        {
            new WorkedContact("W1AW", "20M", null, "CT"),
            new WorkedContact("K5XYZ", "40M", null, "tx"),   // case-insensitive
            new WorkedContact("N0ABC", "20M", null, "CT"),   // duplicate state
            new WorkedContact("DL1ABC", "20M", null, "ZZ"),  // not a real state -> ignored
        };
        var t = new AwardTracker(worked);
        Assert.Equal(2, t.StateCount);       // CT + TX
    }
}

/// <summary>
/// DxccResolver with a loaded cty.dat: it must consult the country file FIRST (exact
/// then longest prefix) and fall back to the curated table when cty.dat has no answer.
/// Every test sets DxccResolver.LoadedCty in a try/finally and resets it to null, and
/// the whole class is serialized (DxccGlobal) so it can't race the curated tests.
/// </summary>
[Collection("DxccGlobal")]
public class DxccResolverWithCtyTests
{
    // Sardinia is NOT in the curated table (which only has "I" -> Italy), so it proves
    // cty.dat takes priority and gives a finer entity. Australia is NOT in this small
    // cty fixture, so it proves the curated fallback still works with cty loaded.
    private const string Cty =
        "United States:  05:  08:  NA:  37.53:  91.67:  5.0:  K:\n" +
        "    AA,K,N,W,=W1AW,=NH7RO/M;\n" +
        "Sardinia:       33:  15:  EU:  40.00:  -9.00:  -1.0:  *IS0:\n" +
        "    IS,IM0;\n";

    private static void WithCty(Action body)
    {
        CtyDatabase? saved = DxccResolver.LoadedCty;
        try
        {
            DxccResolver.LoadedCty = CtyDatabase.Parse(Cty).Database;
            body();
        }
        finally
        {
            DxccResolver.LoadedCty = saved;
        }
    }

    [Fact]
    public void ExactCall_WithPortableSuffix_WinsBeforeReduction() =>
        WithCty(() => Assert.Equal("United States", DxccResolver.Resolve("NH7RO/M")));

    [Fact]
    public void CtyEntity_NotInCuratedTable_IsResolved() =>
        // Without cty this is "Italy" (curated prefix "I"); cty's "IS" prefix refines it.
        WithCty(() => Assert.Equal("Sardinia", DxccResolver.Resolve("IS0ABC")));

    [Fact]
    public void FallsBackToCuratedTable_WhenCtyHasNoMatch() =>
        // Australia isn't in the cty fixture; the curated "VK" still answers.
        WithCty(() => Assert.Equal("Australia", DxccResolver.Resolve("VK2DEF")));

    [Fact]
    public void WithoutCty_IsStillCuratedBehavior()
    {
        // Guard: make sure the fixture really restores the global to null afterward.
        WithCty(() => { });
        Assert.Null(DxccResolver.LoadedCty);
        Assert.Equal("Italy", DxccResolver.Resolve("IS0ABC"));  // curated "I"
    }
}

/// <summary>
/// CtyService: importing/loading a cty.dat file, caching it, and the best-effort
/// download. All of these publish to DxccResolver.LoadedCty, so this class is in the
/// DxccGlobal collection and resets the global after each test.
/// </summary>
[Collection("DxccGlobal")]
public class CtyServiceTests : IDisposable
{
    private const string Cty =
        "United States:  05:  08:  NA:  37.53:  91.67:  5.0:  K:\n    AA,K,N,W,=W1AW;\n" +
        "Sardinia:       33:  15:  EU:  40.00:  -9.00:  -1.0:  *IS0:\n    IS,IM0;\n";

    private readonly string _dir;

    public CtyServiceTests()
    {
        _dir = Path.Combine(Path.GetTempPath(), "irc_cty_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_dir);
    }

    public void Dispose()
    {
        DxccResolver.LoadedCty = null;
        try { Directory.Delete(_dir, recursive: true); } catch { /* best effort */ }
    }

    [Fact]
    public void LoadFromFile_PublishesToResolver()
    {
        string src = Path.Combine(_dir, "cty.dat");
        File.WriteAllText(src, Cty);
        var svc = new CtyService(Path.Combine(_dir, "cache.dat"));

        CtyLoadResult r = svc.LoadFromFile(src);

        Assert.True(r.Success);
        Assert.Equal(2, r.EntityCount);
        Assert.Equal("Sardinia", DxccResolver.Resolve("IS0ABC"));  // now live
    }

    [Fact]
    public void Import_CopiesToCache_AndLoads()
    {
        string src = Path.Combine(_dir, "downloaded.dat");
        File.WriteAllText(src, Cty);
        string cache = Path.Combine(_dir, "sub", "cty.dat");
        var svc = new CtyService(cache);

        CtyLoadResult r = svc.Import(src);

        Assert.True(r.Success);
        Assert.True(File.Exists(cache));                 // cached so it survives restart
        Assert.Equal("Sardinia", DxccResolver.Resolve("IS0ABC"));
    }

    [Fact]
    public void LoadCachedIfPresent_RoundTrips()
    {
        string cache = Path.Combine(_dir, "cty.dat");
        File.WriteAllText(cache, Cty);
        var svc = new CtyService(cache);

        Assert.True(svc.HasCachedFile);
        Assert.True(svc.LoadCachedIfPresent().Success);
    }

    [Fact]
    public void LoadFromFile_MissingFile_FailsGracefully()
    {
        var svc = new CtyService(Path.Combine(_dir, "cache.dat"));
        CtyLoadResult r = svc.LoadFromFile(Path.Combine(_dir, "nope.dat"));
        Assert.False(r.Success);
        Assert.Contains("read", r.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void LoadFromFile_JunkContent_FailsWithClearMessage()
    {
        string src = Path.Combine(_dir, "junk.dat");
        File.WriteAllText(src, "this is not a country file at all");
        var svc = new CtyService(Path.Combine(_dir, "cache.dat"));

        CtyLoadResult r = svc.LoadFromFile(src);
        Assert.False(r.Success);
        Assert.Contains("cty.dat", r.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task DownloadLatestAsync_Success_CachesAndLoads()
    {
        // A real cty.dat is large; pad the fixture past the 1000-char plausibility guard.
        string body = Cty + new string(' ', 1200) + "\n";
        string cache = Path.Combine(_dir, "cty.dat");
        var svc = new CtyService(cache, () => new HttpClient(new StubHandler(body)));

        CtyLoadResult r = await svc.DownloadLatestAsync();

        Assert.True(r.Success);
        Assert.Equal(2, r.EntityCount);
        Assert.True(File.Exists(cache));
        Assert.Equal("Sardinia", DxccResolver.Resolve("IS0ABC"));
    }

    [Fact]
    public async Task DownloadLatestAsync_AllFail_TellsUserToImportByHand()
    {
        var svc = new CtyService(Path.Combine(_dir, "cty.dat"),
            () => new HttpClient(new StubHandler(throwIt: true)));

        CtyLoadResult r = await svc.DownloadLatestAsync();

        Assert.False(r.Success);
        Assert.Contains("Import", r.Message, StringComparison.OrdinalIgnoreCase);
    }

    // Serves a fixed body (or throws) for every request, so the download path is
    // deterministic and offline.
    private sealed class StubHandler : HttpMessageHandler
    {
        private readonly string? _body;
        private readonly bool _throw;
        public StubHandler(string body) { _body = body; _throw = false; }
        public StubHandler(bool throwIt) { _body = null; _throw = throwIt; }

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request, CancellationToken cancellationToken)
        {
            if (_throw) throw new HttpRequestException("simulated network failure");
            return Task.FromResult(new HttpResponseMessage(System.Net.HttpStatusCode.OK)
            {
                Content = new StringContent(_body!)
            });
        }
    }
}

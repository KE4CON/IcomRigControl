using IcomRigControl.Services;
using Xunit;

namespace IcomRigControl.Tests;

/// <summary>
/// Parser tests for CtyDatabase. These exercise only Parse() + the lookup methods and
/// never touch the process-wide DxccResolver.LoadedCty, so they're parallel-safe and
/// need no collection. The fixture is modeled byte-for-byte on the real AD1C cty.dat
/// format (grounded against fldigi's parser + a real WSJT-X cty.dat, 2026-12-04):
/// eight colon-terminated header fields, a comma-separated alias list, the override
/// markers (n)/[n]/&lt;lat/lon&gt;/{aa}, and '=' exact callsigns, each record ending ';'.
/// </summary>
public class CtyDatabaseTests
{
    // Five entities. The US record carries a prefix with (n)[n] zone markers and two
    // '=' exact calls (one with a /M portable suffix). Hawaii overlaps the generic "K"
    // so it tests longest-prefix. Sardinia carries <lat/lon> and {aa} markers. Mongolia
    // carries an [ITU] marker. Spacing mirrors the real file (fields are space-padded).
    private const string Fixture =
        "United States:            05:  08:  NA:   37.53:    91.67:     5.0:  K:\n" +
        "    AA,K,N,W,AB0(4)[7],=W1AW,=NH7RO/M;\n" +
        "Hawaii:                   31:  61:  OC:   21.25:   157.98:   -10.0:  KH6:\n" +
        "    KH6,KH7,NH6,WH6,AH6,=KH6XYZ;\n" +
        "Alaska:                   01:  01:  NA:   61.40:  -148.87:     9.0:  KL:\n" +
        "    KL,NL,WL,AL;\n" +
        "Sardinia:                 33:  15:  EU:   40.00:    -9.00:    -1.0:  *IS0:\n" +
        "    IS,IW0U<40.00/-9.00>,IM0{EU};\n" +
        "Mongolia:                 23:  32:  AS:   46.77:   102.17:    -8.0:  JT:\n" +
        "    JT[33],JU,JV;\n";

    private static CtyDatabase Parse() => CtyDatabase.Parse(Fixture).Database;

    [Fact]
    public void Parse_CountsAllFiveEntities()
    {
        CtyParseResult r = CtyDatabase.Parse(Fixture);
        Assert.Equal(5, r.EntityCount);
        Assert.Empty(r.Warnings);
        Assert.True(r.PrefixCount >= 12);          // AA,K,N,W,AB0,KH6..AH6,KL..AL,IS0,IS,IW0U,IM0,JT,JU,JV
        Assert.Equal(3, r.ExactCount);             // =W1AW, =NH7RO/M, =KH6XYZ
    }

    [Theory]
    [InlineData("W1AW", "United States")]
    [InlineData("NH7RO/M", "United States")]       // exact call keeps its /suffix
    [InlineData("KH6XYZ", "Hawaii")]
    public void LookupExact_FindsExactCalls(string call, string entity) =>
        Assert.Equal(entity, Parse().LookupExact(call));

    [Fact]
    public void LookupExact_UnknownCall_IsNull() =>
        Assert.Null(Parse().LookupExact("ZZ9ZZ"));

    [Theory]
    [InlineData("KH6ABC", "Hawaii")]               // KH6 beats the generic K
    [InlineData("K5XYZ", "United States")]
    [InlineData("AB0DEF", "United States")]        // (4)[7] markers stripped to "AB0"
    [InlineData("KL7AA", "Alaska")]
    [InlineData("IS0ABC", "Sardinia")]             // primary "*IS0" -> "IS0" (star stripped)
    [InlineData("IW0UAA", "Sardinia")]             // <lat/lon> marker stripped to "IW0U"
    [InlineData("IM0XX", "Sardinia")]              // {EU} marker stripped to "IM0"
    [InlineData("JT5ABC", "Mongolia")]             // [33] marker stripped to "JT"
    public void LookupPrefix_LongestMatchWins_MarkersStripped(string call, string entity) =>
        Assert.Equal(entity, Parse().LookupPrefix(call));

    [Fact]
    public void LookupPrefix_UnknownPrefix_IsNull() =>
        Assert.Null(Parse().LookupPrefix("QZ9ZZ"));

    [Fact]
    public void Parse_EmptyOrNull_IsEmptyWithWarning()
    {
        CtyParseResult r = CtyDatabase.Parse("");
        Assert.Equal(0, r.EntityCount);
        Assert.NotEmpty(r.Warnings);
        Assert.Null(r.Database.LookupPrefix("K"));
    }

    [Fact]
    public void Parse_SkipsMalformedRecord_ButKeepsGoodOnes()
    {
        // A junk record (too few fields) between two good ones must be skipped, not fatal.
        string text =
            "England:   14:  27:  EU:  52.00:  0.00:  0.0:  G:\n    G,M,2E;\n" +
            "this is not a record;\n" +
            "France:    14:  27:  EU:  46.00:  -2.00:  -1.0:  F:\n    F,TM;\n";
        CtyParseResult r = CtyDatabase.Parse(text);
        Assert.Equal(2, r.EntityCount);
        Assert.NotEmpty(r.Warnings);
        Assert.Equal("England", r.Database.LookupPrefix("G3ABC"));
        Assert.Equal("France", r.Database.LookupPrefix("F6ABC"));
    }
}

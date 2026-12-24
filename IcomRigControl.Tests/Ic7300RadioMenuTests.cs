using System.Linq;
using IcomRigControl.RigModel;
using IcomRigControl.Services;
using Xunit;

namespace IcomRigControl.Tests;

/// The original IC-7300's Radio Menu, rebuilt from its full manual 11a (Icom Europe,
/// IC-7300_ENG_IM_Advanced_11a_web.pdf, command table pp.19-3..19-7, formats pp.19-9, 19-10, 19-12).
public class Ic7300RadioMenuTests
{
    private static System.Collections.Generic.Dictionary<string, SetItemDef> Items() =>
        RadioMenuCatalog.Load(RadioModel.IC7300).Items.ToDictionary(i => i.Item);

    [Fact]
    public void Catalog_RunsTo0217_AndOnlyTheOpeningMessageIsLeftOut()
    {
        var items = Items();
        Assert.Equal(217, items.Count);
        Assert.Equal(new[] { "0091" }, items.Values.Where(i => i.Deferred).Select(i => i.Item));
        Assert.Equal("PTT Port Function", items["0217"].Name);
        Assert.Equal("PTT Input + SEND Output", items["0217"].Options![1]);
    }

    [Fact]
    public void ScopeEdges_HaveTheirBand_AndThreeBytesPerEdge()
    {
        var items = Items();
        var e = items["0127"];                      // edge 1, 11.00-15.00 MHz band
        Assert.Equal("edges", e.Type);
        Assert.Equal(new[] { 11_000, 15_000 }, e.Range);
        Assert.Equal(3, e.EdgeBytes);
        Assert.Equal(new[] { 60_000, 74_800 }, items["0216"].Range);   // edge 4 of the last band
        Assert.Equal(52, items.Values.Count(i => i.Type == "edges"));   // 13 bands x 4 edges
        Assert.StartsWith("Scope edge 3", items["0144"].Name);          // the table misprints "edge 2"
    }

    [Fact]
    public void ScopeEdges_EncodeAsTheManualShows()
    {
        var def = Items()["0121"];                  // 6.00-8.00 MHz band
        // 7.000 / 7.300 MHz: 1 kHz|0, 100 kHz|10 kHz, 10 MHz|1 MHz, lower then higher.
        var bytes = RadioMenuCatalog.EncodeEdges(def, 7_000, 7_300);
        Assert.Equal(new byte[] { 0x00, 0x00, 0x07, 0x00, 0x30, 0x07 }, bytes);
        Assert.Equal((7_000, 7_300), RadioMenuCatalog.DecodeEdges(def, bytes));
        Assert.Equal(new byte[] { 0x50, 0x12, 0x14 }, RadioMenuCatalog.EncodeEdgeKhz(14_125, 3));
        Assert.Equal(new byte[] { 0x50, 0x12, 0x44, 0x01 }, RadioMenuCatalog.EncodeEdgeKhz(144_125, 4)); // IC-705 width
        Assert.Equal(144_125, RadioMenuCatalog.DecodeEdgeKhz(new byte[] { 0x50, 0x12, 0x44, 0x01 }));
    }

    [Fact]
    public void ScopeEdges_RefuseAPairOutsideTheBandOrBackwards()
    {
        var def = Items()["0121"];
        Assert.Null(RadioMenuCatalog.CheckEdges(def, 7_000, 7_300));
        Assert.NotNull(RadioMenuCatalog.CheckEdges(def, 7_300, 7_000));
        Assert.NotNull(RadioMenuCatalog.CheckEdges(def, 5_900, 7_300));
        Assert.NotNull(RadioMenuCatalog.CheckEdges(def, 7_000, 8_100));
        Assert.True(RadioMenuCatalog.TryParseEdgeMhz("7,150", out var k) && k == 7_150);
        Assert.False(RadioMenuCatalog.TryParseEdgeMhz("abc", out _));
    }

    [Fact]
    public void FormatPageItems_AreTyped()
    {
        var items = Items();
        Assert.Equal("offset", items["0031"].Type);                     // p.19-10, same layout as the 705 and MK2
        Assert.Equal(new byte[] { 0x00, 0x60, 0x00, 0x01 }, RadioMenuCatalog.Encode(items["0032"], -600));
        foreach (var c in new[] { "0104", "0105", "0106", "0152", "0154", "0167", "0171", "0172" })
            Assert.Equal("color", items[c].Type);
        Assert.Equal(new[] { "AUTOTUNE", "PRESET", "Voice/Keyer/RTTY Memory 1", "Voice/Keyer/RTTY Memory 2",
                             "Voice/Keyer/RTTY Memory 3", "Voice/Keyer/RTTY Memory 4" },
                     items["0199"].Options!.OrderBy(o => o.Key).Select(o => o.Value));
        Assert.Equal(20, items["0202"].Options!.Count);
        Assert.Equal("TUNER", items["0203"].Options![19]);
        Assert.Equal("toggle", items["0035"].Type);                     // "00 or 01" in the manual
        Assert.Equal("IF", items["0059"].Options![1]);
        Assert.Equal(new[] { 1, 9999 }, items["0157"].Range);
    }

    [Fact]
    public void ScopeEdges_OnTheMk2AndIc705_UseTheSameType()
    {
        var mk2 = RadioMenuCatalog.Load(RadioModel.IC7300MK2).Items.ToDictionary(i => i.Item);
        Assert.Equal(52, mk2.Values.Count(i => i.Type == "edges"));     // MK2 ref pp.11-12: 13 bands x 4
        Assert.Equal(new[] { 6_000, 8_000 }, mk2["0165"].Range);        // 6.00-8.00, No.2
        Assert.Equal(3, mk2["0165"].EdgeBytes);
        Assert.True(mk2["0101"].Deferred);                               // network address: left off on purpose

        var r705 = RadioMenuCatalog.Load(RadioModel.IC705).Items.ToDictionary(i => i.Item);
        Assert.Equal(51, r705.Values.Count(i => i.Type == "edges"));    // 17 bands x 3
        Assert.Equal(new[] { 400_000, 470_000 }, r705["0238"].Range);
        Assert.Equal(4, r705["0238"].EdgeBytes);                         // IC-705 ref p.20: four bytes per edge
        var two = r705["0233"];                                         // 137.00-200.00 MHz band
        Assert.Null(RadioMenuCatalog.CheckEdges(two, 144_000, 148_000));
        Assert.Equal(new byte[] { 0x00, 0x00, 0x44, 0x01, 0x00, 0x00, 0x48, 0x01 },
                     RadioMenuCatalog.EncodeEdges(two, 144_000, 148_000));
        Assert.Equal(new[] { 1, 9999 }, r705["0248"].Range);           // Present Number, "0001 ~ 9999"
    }
}

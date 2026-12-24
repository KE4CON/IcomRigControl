using System.Linq;
using IcomRigControl.RigModel;
using IcomRigControl.Services;
using Xunit;

namespace IcomRigControl.Tests;

/// Group 7b of "control every radio feature Icom documents": the IC-705 Radio Menu items past 0238
/// (IC-705 CI-V Reference v1 pp.11-14), the color items (IC-705 ref p.20, MK2 ref p.22: R, G, B,
/// each 2-byte BCD 0000-0255) and complete pick-lists (the typing step used to stop at the first ")"
/// inside a label, and could not expand "00=0.0s ~ 20=2.0s").
public class FullCivGroup7bTests
{
    [Fact]
    public void Color_IsThreeTwoByteBcdParts()
    {
        Assert.Equal(new byte[] { 0x02, 0x55, 0x01, 0x28, 0x00, 0x00 }, RadioMenuCatalog.EncodeColor(255, 128, 0));
        Assert.Equal((255, 128, 0), RadioMenuCatalog.DecodeColor(new byte[] { 0x02, 0x55, 0x01, 0x28, 0x00, 0x00 }));
        Assert.Equal(new byte[] { 0x02, 0x55, 0x00, 0x00, 0x00, 0x00 }, RadioMenuCatalog.EncodeColor(300, -4, 0)); // clamped
        Assert.Null(RadioMenuCatalog.DecodeColor(new byte[] { 0x02, 0x55, 0x01 }));
    }

    [Theory]
    [InlineData(RadioModel.IC705, new[] { "0180", "0181", "0182", "0240", "0242", "0258", "0262", "0263" })]
    [InlineData(RadioModel.IC7300MK2, new[] { "0144", "0145", "0146", "0205", "0207", "0229", "0233", "0234", "0249", "0250", "0251", "0252" })]
    public void ColorItems_AreTypedAndEditable(RadioModel model, string[] codes)
    {
        var items = RadioMenuCatalog.Load(model).Items.ToDictionary(i => i.Item);
        foreach (var c in codes)
        {
            Assert.Equal("color", items[c].Type);
            Assert.True(items[c].Editable);
        }
    }

    [Fact]
    public void Ic705_Catalog_RunsTo0362()
    {
        var items = RadioMenuCatalog.Load(RadioModel.IC705).Items.ToDictionary(i => i.Item);
        Assert.Equal("Compass Direction", items["0362"].Name);
        Assert.Equal(new[] { "Heading Up", "North Up", "South Up" }, items["0362"].Options!.OrderBy(k => k.Key).Select(k => k.Value));
        Assert.Equal("VOX DELAY", items["0359"].Name);
        Assert.Equal(21, items["0359"].Options!.Count);
        Assert.Equal("2.0s", items["0359"].Options![20]);
        Assert.Equal("toggle", items["0339"].Type);            // a footnote mark after the code ("0339*6")
        Assert.Equal("GPS", items["0339"].Category);
        Assert.Equal("SCOPE", items["0173"].Category);         // was filed under SD Card
        Assert.Equal("NB Level", items["0356"].Name);
    }

    [Fact]
    public void PickLists_HaveEveryChoice()
    {
        var mk2 = RadioMenuCatalog.Load(RadioModel.IC7300MK2).Items.ToDictionary(i => i.Item);
        Assert.Equal(new[] { "OFF", "ON (Default)", "ON (User)", "ON (User) & TX Limit" },
                     mk2["0025"].Options!.OrderBy(k => k.Key).Select(k => k.Value));
        Assert.Equal(18, mk2["0221"].Options!.Count);           // CW dot/dash ratio 28-45
        Assert.Equal("1:1:4.5", mk2["0221"].Options![45]);
        Assert.Equal("255.255.255.0 (24 bit)", mk2["0103"].Options![24]);

        var i7300 = RadioMenuCatalog.Load(RadioModel.IC7300).Items.ToDictionary(i => i.Item);
        Assert.Equal(21, i7300["0191"].Options!.Count);          // VOX delay 0.0-2.0 sec
        Assert.Equal("1.5 sec.", i7300["0191"].Options![15]);
        Assert.Equal(new[] { "Filter center", "Carrier point" }, i7300["0100"].Options!.OrderBy(k => k.Key).Select(k => k.Value));
    }
}

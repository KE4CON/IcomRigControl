using System.Linq;
using IcomRigControl.CivEngine;
using IcomRigControl.RigModel;
using IcomRigControl.Services;
using Xunit;

namespace IcomRigControl.Tests;

// Phase 1 engine for the data-driven Radio Menu: the generic 1A 05 SET-menu read/write
// plumbing (Transceiver) and the per-radio catalog loader + value coercion (Services).
public class RadioMenuTests
{
    // ── Write/read frames (Transceiver + CivFrameBuilder) ─────────────────────

    [Fact]
    public async Task SetSetItemAsync_SendsCorrect1A05Frame_CachesAndRaises()
    {
        var transport = new FakeCivTransport();
        var tx = new Transceiver(transport, RadioModel.IC7300);
        (byte Hi, byte Lo, byte[] Value)? raised = null;
        tx.SetItemChanged += (_, e) => raised = e;

        await tx.SetSetItemAsync(0x00, 0x29, new byte[] { 0x02 }); // IC-7300 Time-Out Timer = 2

        // FE FE <radio 0x94> <controller E0> 1A 05 <hi> <lo> <value> FD
        Assert.Equal(new byte[] { 0xFE, 0xFE, 0x94, 0xE0, 0x1A, 0x05, 0x00, 0x29, 0x02, 0xFD },
                     transport.WrittenFrames.Last());
        Assert.Equal(new byte[] { 0x02 }, tx.SetItems[(0x00, 0x29)]);
        Assert.NotNull(raised);
        Assert.Equal((0x00, 0x29), (raised!.Value.Hi, raised.Value.Lo));
    }

    [Theory]
    // Same "Beep Level" setting lives at a DIFFERENT item number per radio — the per-model
    // catalogs exist precisely for this, and the frame carries both the right address AND item.
    [InlineData(RadioModel.IC705, 0xA4, 0x00, 0x29)]      // 705 Beep Level = 0029
    [InlineData(RadioModel.IC7300MK2, 0xB6, 0x00, 0x22)]  // MK2 Beep Level = 0022
    public async Task SetSetItem_UsesRadioAddressAndItemBytes(RadioModel model, byte addr, byte hi, byte lo)
    {
        var transport = new FakeCivTransport();
        var tx = new Transceiver(transport, model);

        await tx.SetSetItemAsync(hi, lo, new byte[] { 0x01 });

        Assert.Equal(new byte[] { 0xFE, 0xFE, addr, 0xE0, 0x1A, 0x05, hi, lo, 0x01, 0xFD },
                     transport.WrittenFrames.Last());
    }

    [Fact]
    public async Task ReadSetItemAsync_SendsRequestFrame_NoValue()
    {
        var transport = new FakeCivTransport();
        var tx = new Transceiver(transport, RadioModel.IC7300);

        await tx.ReadSetItemAsync(0x00, 0x29);

        Assert.Equal(new byte[] { 0xFE, 0xFE, 0x94, 0xE0, 0x1A, 0x05, 0x00, 0x29, 0xFD },
                     transport.WrittenFrames.Last());
    }

    [Fact]
    public void Incoming1A05Reply_UpdatesCache_AndRaisesSetItemChanged()
    {
        var transport = new FakeCivTransport();
        var tx = new Transceiver(transport, RadioModel.IC7300);
        (byte Hi, byte Lo, byte[] Value)? raised = null;
        tx.SetItemChanged += (_, e) => raised = e;

        // Radio → controller: FE FE E0 94 1A 05 00 29 03 FD
        transport.SimulateIncoming(new byte[] { 0xFE, 0xFE, 0xE0, 0x94, 0x1A, 0x05, 0x00, 0x29, 0x03, 0xFD });

        Assert.True(tx.SetItems.ContainsKey((0x00, 0x29)));
        Assert.Equal(new byte[] { 0x03 }, tx.SetItems[(0x00, 0x29)]);
        Assert.NotNull(raised);
        Assert.Equal(new byte[] { 0x03 }, raised!.Value.Value);
    }

    // ── Catalog loading (per-radio, from the embedded JSON) ───────────────────

    [Theory]
    [InlineData(RadioModel.IC705)]
    [InlineData(RadioModel.IC7300MK2)]
    [InlineData(RadioModel.IC7300)]
    public void Catalog_Loads_WithActiveItems(RadioModel model)
    {
        var cat = RadioMenuCatalog.Load(model);
        Assert.NotEmpty(cat.Items);
        Assert.True(cat.ActiveItems.Count() > 80, $"{model} should expose a full SET menu");
        Assert.All(cat.ActiveItems, i => Assert.False(string.IsNullOrWhiteSpace(i.Name)));
    }

    [Fact]
    public void Catalog_IsPerRadio_705HasDvSet_7300DoesNot()
    {
        var c705 = RadioMenuCatalog.Load(RadioModel.IC705);
        var c7300 = RadioMenuCatalog.Load(RadioModel.IC7300);

        Assert.Contains(c705.ByCategory, g => g.Key == "DV Set");   // 705 has D-STAR
        Assert.DoesNotContain(c7300.ByCategory, g => g.Key == "DV Set");
    }

    [Fact]
    public void Catalog_HasGroundedAnchorItem_BeepLevel()
    {
        // 705 Beep Level is item 0029, a 0-255 level — the spot-verified anchor.
        var beep = RadioMenuCatalog.Load(RadioModel.IC705).Items.First(i => i.Item == "0029");
        Assert.Equal((byte)0x00, beep.Hi);
        Assert.Equal((byte)0x29, beep.Lo);
        Assert.Equal("level", beep.Type);
        Assert.Contains("Beep", beep.Name);
    }

    // ── Value ⇄ bytes coercion ────────────────────────────────────────────────

    private static SetItemDef Def(string type, int[]? range = null) =>
        new("0000", 0x00, 0x00, "Function", null, "x", type, range, null, "", false, false, 0);

    [Fact]
    public void Encode_Decode_Toggle()
    {
        var d = Def("toggle");
        Assert.Equal(new byte[] { 0x01 }, RadioMenuCatalog.Encode(d, 1));
        Assert.Equal(new byte[] { 0x00 }, RadioMenuCatalog.Encode(d, 0));
        Assert.Equal(1, RadioMenuCatalog.Decode(d, new byte[] { 0x01 }));
        Assert.Equal(0, RadioMenuCatalog.Decode(d, new byte[] { 0x00 }));
    }

    [Fact]
    public void Encode_Decode_Enum()
    {
        var d = Def("enum", new[] { 0, 5 });
        Assert.Equal(new byte[] { 0x03 }, RadioMenuCatalog.Encode(d, 3));
        Assert.Equal(3, RadioMenuCatalog.Decode(d, new byte[] { 0x03 }));
    }

    // Regression (2026-12-24): enum codes of 10 or more are BCD on the wire (VOX delay "00 ~ 20",
    // CW dot/dash ratio "28 ~ 45"); they used to go out as plain binary (15 ⇒ 0x0F).
    [Theory]
    [InlineData(10, 0x10)]
    [InlineData(15, 0x15)]
    [InlineData(28, 0x28)]
    [InlineData(45, 0x45)]
    [InlineData(60, 0x60)]
    public void Encode_Decode_Enum_IsBcd_ForTwoDigitCodes(int code, byte wire)
    {
        var d = Def("enum", new[] { 0, 60 });
        Assert.Equal(new[] { wire }, RadioMenuCatalog.Encode(d, code));
        Assert.Equal(code, RadioMenuCatalog.Decode(d, new[] { wire }));
    }

    [Fact]
    public void Encode_Decode_Signed_MapsMinusFiveToPlusFive()
    {
        var d = Def("signed", new[] { -5, 5 });
        Assert.Equal(new byte[] { 0x00 }, RadioMenuCatalog.Encode(d, -5)); // -5 ⇒ 00
        // Regression (2026-12-24): +5 is BCD 10 = 0x10, not binary 0x0A.
        Assert.Equal(new byte[] { 0x10 }, RadioMenuCatalog.Encode(d, 5));  // +5 ⇒ BCD 10
        Assert.Equal(-5, RadioMenuCatalog.Decode(d, new byte[] { 0x00 }));
        Assert.Equal(5, RadioMenuCatalog.Decode(d, new byte[] { 0x10 }));
        Assert.Equal(0, RadioMenuCatalog.Decode(d, new byte[] { 0x05 }));
    }

    [Fact]
    public void Encode_Decode_Level_RoundTrips()
    {
        var d = Def("level", new[] { 0, 255 });
        foreach (var v in new[] { 0, 40, 128, 255 })
        {
            var bytes = RadioMenuCatalog.Encode(d, v);
            Assert.Equal(2, bytes.Length);                 // 2-byte BCD
            Assert.Equal(v, RadioMenuCatalog.Decode(d, bytes));
        }
    }

    // ── "pair" items (RX HPF/LPF, TX passband edges) — two BCD fields ─────────
    [Theory]
    // field A, field B -> 2 BCD bytes (grounded: HPF/LPF 7300 manual p.19-9, values are BCD).
    [InlineData(0, 25, 0x00, 0x25)]    // HPF Through / LPF Through
    [InlineData(20, 24, 0x20, 0x24)]   // HPF 2000 Hz (BCD 20) / LPF 2400 Hz (BCD 24)
    [InlineData(1, 5, 0x01, 0x05)]     // HPF 100 Hz / LPF 500 Hz
    [InlineData(3, 0, 0x03, 0x00)]     // TBW higher-edge idx 3 / lower-edge idx 0
    public void EncodePair_IsBcdPerField_RoundTrips(int a, int b, byte b0, byte b1)
    {
        Assert.Equal(new byte[] { b0, b1 }, RadioMenuCatalog.EncodePair(a, b));
        var d = RadioMenuCatalog.DecodePair(new byte[] { b0, b1 });
        Assert.NotNull(d);
        Assert.Equal((a, b), d!.Value);
    }

    [Fact]
    public void Catalog_7300_HasActiveHpfLpfPair_WithOptions()
    {
        // SSB RX HPF/LPF = item 0001 on the IC-7300; now an active "pair" item.
        var it = RadioMenuCatalog.Load(RadioModel.IC7300).Items.First(i => i.Item == "0001");
        Assert.Equal("pair", it.Type);
        Assert.False(it.Deferred);
        Assert.True(it.Editable);
        Assert.Equal("HPF", it.LabelA);
        Assert.Equal("LPF", it.LabelB);
        Assert.NotNull(it.Options);
        Assert.NotNull(it.OptionsB);
        Assert.Equal("Through", it.Options![0]);        // HPF 00 = Through
        Assert.Equal("Through", it.OptionsB![25]);      // LPF 25 = Through
    }
}

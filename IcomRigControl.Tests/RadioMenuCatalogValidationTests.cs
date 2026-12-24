using System.Collections.Generic;
using System.Linq;
using IcomRigControl.RigModel;
using IcomRigControl.Services;
using Xunit;

namespace IcomRigControl.Tests;

// CI enforcement of the SET-menu catalog's structural invariants — the C# mirror of the Python
// validate_catalog.py (docs/internal/reference/setitems-extract). This runs on every PR's
// "Build and Test", so the WHOLE CLASS of extraction/typing error fails the build regardless of
// anyone's memory: a dropped row shows up as a contiguity gap, a shadowed row as a duplicate, a
// mis-typed item as a missing required field. (This is what would have caught the IC-705 "Tone
// Control" mis-grounding — 18 items missing, 10 mislabeled — before it shipped.)
public class RadioMenuCatalogValidationTests
{
    // Known-legit code gaps: the model genuinely lacks the band/mode the numbering reserves,
    // verified against the CI-V reference page images. A NEW gap means a dropped row -> fail.
    //   IC-705:  0040 (no 70 MHz TX-delay), 0122 (no 70 MHz SEND output) — the 705 has no 4 m band.
    //   IC-7300MK2: 0054-0056.
    //   IC-7300:  none — items 0001-0199 are fully contiguous (two-tool verified from the full manual).
    private static readonly Dictionary<RadioModel, HashSet<int>> KnownGaps = new()
    {
        [RadioModel.IC705] = new HashSet<int> { 40, 122 },
        [RadioModel.IC7300MK2] = new HashSet<int> { 54, 55, 56 },
        [RadioModel.IC7300] = new HashSet<int>(),
    };

    // The two-tool-regenerated catalogs (IC-7300 from the full-manual §19 CI-V table, pages 162-165).
    [Theory]
    [InlineData(RadioModel.IC705)]
    [InlineData(RadioModel.IC7300MK2)]
    [InlineData(RadioModel.IC7300)]
    public void Catalog_HasNoDuplicates_AndNoUnexpectedGaps(RadioModel model)
    {
        var codes = RadioMenuCatalog.Load(model).Items.Select(i => int.Parse(i.Item)).ToList();

        Assert.Equal(codes.Count, codes.Distinct().Count());        // no duplicate / shadowed rows

        var known = KnownGaps[model];
        var present = codes.ToHashSet();
        var unexpected = Enumerable.Range(codes.Min(), codes.Max() - codes.Min() + 1)
                                   .Where(n => !present.Contains(n) && !known.Contains(n))
                                   .ToList();
        Assert.True(unexpected.Count == 0,
            $"{model}: unexpected SET-item code gaps (a gap means a dropped row): " +
            string.Join(", ", unexpected.Select(n => n.ToString("D4"))));
    }

    [Theory]
    [InlineData(RadioModel.IC705)]
    [InlineData(RadioModel.IC7300MK2)]
    [InlineData(RadioModel.IC7300)]
    public void Catalog_EveryItem_IsWellFormedForItsType(RadioModel model)
    {
        foreach (var it in RadioMenuCatalog.Load(model).Items)
        {
            Assert.False(string.IsNullOrWhiteSpace(it.Name), $"{model} {it.Item}: blank name");
            switch (it.Type)
            {
                case "pair":   // two BCD fields -> needs both option tables and both captions
                    Assert.True(it.Options is { Count: > 0 }, $"{model} {it.Item}: pair missing Options (field A)");
                    Assert.True(it.OptionsB is { Count: > 0 }, $"{model} {it.Item}: pair missing OptionsB (field B)");
                    Assert.False(string.IsNullOrEmpty(it.LabelA), $"{model} {it.Item}: pair missing LabelA");
                    Assert.False(string.IsNullOrEmpty(it.LabelB), $"{model} {it.Item}: pair missing LabelB");
                    break;
                case "enum":   // every code in the reference's "NN ~ MM" range must be choosable (regression 2026-12-24)
                    if (System.Text.RegularExpressions.Regex.Match(it.DataRaw ?? "", @"^(\d\d) ~ (\d\d)$") is { Success: true } m && it.Options is { Count: > 0 })
                        for (int c = int.Parse(m.Groups[1].Value); c <= int.Parse(m.Groups[2].Value); c++)
                            Assert.True(it.Options.ContainsKey(c), $"{model} {it.Item} ({it.Name}): enum code {c} has no option");
                    break;
                case "edges":  // band-scope edges: the item's band as [low,high] kHz, 3 or 4 BCD bytes per edge
                    Assert.True(it.Range is { Length: 2 } && it.Min < it.Max, $"{model} {it.Item}: edges missing its band range");
                    Assert.Contains(it.EdgeBytes, new[] { 3, 4 });
                    break;
                case "signed":
                case "level":
                    Assert.True(it.Range is { Length: 2 }, $"{model} {it.Item}: {it.Type} missing [min,max] range");
                    break;
            }
        }
    }
}

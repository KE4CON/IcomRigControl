using System;
using System.Linq;
using IcomRigControl.Services;
using Xunit;

namespace IcomRigControl.Tests;

/// <summary>Pure tests for the CW trainer's session generator and scorer.</summary>
public class CwTrainerTests
{
    [Fact]
    public void BuildGroups_HasRightShape_AndOnlyUsesAllowedChars()
    {
        var chars = new[] { 'K', 'M', 'R' };
        string s = CwTrainer.BuildGroups(chars, 5, 4, new Random(1));
        var groups = s.Split(' ');
        Assert.Equal(5, groups.Length);
        Assert.All(groups, g => Assert.Equal(4, g.Length));
        Assert.All(s.Where(c => c != ' '), c => Assert.Contains(c, chars));
    }

    [Fact]
    public void BuildGroups_EmptyInputs_ReturnEmpty()
    {
        Assert.Equal("", CwTrainer.BuildGroups(Array.Empty<char>(), 5, 4, new Random(1)));
        Assert.Equal("", CwTrainer.BuildGroups(new[] { 'A' }, 0, 4, new Random(1)));
        Assert.Equal("", CwTrainer.BuildGroups(new[] { 'A' }, 5, 0, new Random(1)));
    }

    [Fact]
    public void BuildFromList_PicksFromTheList()
    {
        var words = new[] { "CQ", "DE", "73" };
        string s = CwTrainer.BuildFromList(words, 6, new Random(2));
        var picked = s.Split(' ');
        Assert.Equal(6, picked.Length);
        Assert.All(picked, w => Assert.Contains(w, words));
    }

    [Fact]
    public void Score_PerfectCopy_Is100Percent()
    {
        var r = CwTrainer.Score("KMR KMR", "kmrkmr");
        Assert.Equal(6, r.Total);
        Assert.Equal(6, r.Correct);
        Assert.Equal(100.0, r.AccuracyPercent, 3);
        Assert.Equal("KMRKMR", r.Diff);
    }

    [Fact]
    public void Score_IsCaseAndSpaceInsensitive()
    {
        var r = CwTrainer.Score("R E A", "rea");
        Assert.Equal(3, r.Total);
        Assert.Equal(3, r.Correct);
    }

    [Fact]
    public void Score_WrongCharacter_IsMarked()
    {
        var r = CwTrainer.Score("KMR", "KNR");
        Assert.Equal(3, r.Total);
        Assert.Equal(2, r.Correct);
        Assert.Contains("[M≠N]", r.Diff);
        Assert.Equal(200.0 / 3, r.AccuracyPercent, 3);
    }

    [Fact]
    public void Score_MissingAndExtraCharacters_AreMarked()
    {
        // Positional compare: "KMR" vs "KR" -> K ok, then M≠R, then R missing.
        var missing = CwTrainer.Score("KMR", "KR");
        Assert.Equal(3, missing.Total);
        Assert.Equal(1, missing.Correct);
        Assert.Contains("[R?]", missing.Diff);     // an expected char had nothing typed for it

        var extra = CwTrainer.Score("KM", "KMR");
        Assert.Equal(2, extra.Total);
        Assert.Contains("[+R]", extra.Diff);        // an extra char was typed
    }
}

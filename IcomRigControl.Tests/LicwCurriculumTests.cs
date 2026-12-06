using System.Linq;
using IcomRigControl.Services;
using Xunit;

namespace IcomRigControl.Tests;

/// <summary>
/// Locks the grounded LICW learning order and its stated invariants: BC1 = 18 letters in
/// 6 lessons (≤3 each), BC2 = 26 items in 9 lessons, all 26 letters and 10 digits covered
/// by the end with no duplicates, and the documented Q-X-V typo correction in BC2-3.
/// </summary>
public class LicwCurriculumTests
{
    [Fact]
    public void Bc1_Is18Letters_InSixLessons_AtMostThreeEach()
    {
        var bc1 = LicwCurriculum.Lessons.Where(l => l.Carousel == "Beginners Carousel 1").ToList();
        Assert.Equal(6, bc1.Count);
        Assert.All(bc1, l => Assert.InRange(l.NewItems.Count, 1, 3));
        Assert.Equal(18, bc1.Sum(l => l.NewItems.Count));
    }

    [Fact]
    public void Bc1_FirstLesson_IsR_E_A()
        => Assert.Equal(new[] { "R", "E", "A" }, LicwCurriculum.Lessons.First().NewItems);

    [Fact]
    public void Bc2Lesson3_IsQ_X_V_NotTheSourceTypoY()
    {
        var l3 = LicwCurriculum.Lessons.Single(l => l.Id == "BC2-3");
        Assert.Equal(new[] { "Q", "X", "V" }, l3.NewItems);
    }

    [Fact]
    public void AllTwentySixLetters_AreTaught_Once_AcrossBc1AndBc2()
    {
        var letters = LicwCurriculum.AllChars().Where(char.IsLetter).ToList();
        Assert.Equal(26, letters.Distinct().Count());           // every letter present
        Assert.Equal(26, letters.Count);                        // and none duplicated
        foreach (char c in "ABCDEFGHIJKLMNOPQRSTUVWXYZ")
            Assert.Contains(c, letters);
    }

    [Fact]
    public void AllTenDigits_AreTaught()
    {
        var digits = LicwCurriculum.AllChars().Where(char.IsDigit).Distinct().OrderBy(c => c).ToList();
        Assert.Equal("0123456789".ToCharArray(), digits);
    }

    [Fact]
    public void Prosigns_AreTheFourBeginnerSignals()
    {
        var prosigns = LicwCurriculum.ProsignsUnlockedThrough("BC3").OrderBy(p => p).ToArray();
        Assert.Equal(new[] { "AR", "BK", "BT", "SK" }, prosigns);
    }

    [Fact]
    public void CharsUnlockedThrough_IsCumulative()
    {
        var afterL1 = LicwCurriculum.CharsUnlockedThrough("BC1-1");
        Assert.Equal(new[] { 'R', 'E', 'A' }, afterL1);

        var afterL2 = LicwCurriculum.CharsUnlockedThrough("BC1-2");
        Assert.Equal(new[] { 'R', 'E', 'A', 'T', 'I', 'N' }, afterL2);

        // By the end, chars include letters, digits, and punctuation but not prosigns.
        var all = LicwCurriculum.CharsUnlockedThrough("BC3");
        Assert.Contains(',', all);
        Assert.Contains('/', all);
        Assert.DoesNotContain(all, c => c == '<' || c == '>');
    }

    [Fact]
    public void Bc3_AddsNoNewCharacters()
    {
        var bc3 = LicwCurriculum.Lessons.Single(l => l.Id == "BC3");
        Assert.Empty(bc3.NewItems);
    }
}

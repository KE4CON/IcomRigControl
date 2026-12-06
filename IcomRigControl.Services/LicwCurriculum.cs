using System;
using System.Collections.Generic;
using System.Linq;

namespace IcomRigControl.Services;

/// <summary>
/// One lesson in the Long Island CW Club (LICW) learning order. <see cref="NewItems"/>
/// are the items introduced in this lesson, each a single sounded token: a letter/digit
/// ("R", "5"), a punctuation mark (",", "?", "/"), or a prosign name ("AR", "SK", "BT",
/// "BK"). Single-character items are the typable characters the copy trainer scores;
/// prosigns are two-letter run-together signals practiced by sound.
/// </summary>
public record CwLesson(string Id, string Name, string Carousel, IReadOnlyList<string> NewItems);

/// <summary>
/// The LICW character learning order — the sequence in which the Long Island CW Club
/// introduces characters across its Beginners Carousels. Characters are introduced no
/// more than three at a time, one at a time within a lesson, Koch-style.
///
/// GROUNDED (never-guess) on the official LICW ⇄ Morse Code Ninja partnership curriculum
/// (https://morsecode.ninja/licw/), cross-checked against the LICW Curriculum Guide
/// (v5.1, longislandcwclub.org/licw-guides), which independently confirms the structure
/// and counts: BC1 = 18 characters in 6 lessons; BC2 = 26 characters in 9 lessons
/// (letters, numbers, punctuation, and the prosigns AR/SK/BT/BK); BC3 = no new characters
/// (review plus on-air operating). By the end of BC2 all 26 letters, all 10 digits, the
/// common punctuation, and the four beginner prosigns have been taught.
///
/// ONE DELIBERATE TYPO CORRECTION, documented: the morsecode.ninja page lists "Y" in both
/// BC2 Lesson 1 and Lesson 3 and never lists "V" at all — impossible, since both LICW
/// sources state every one of the 26 letters is covered by the end of BC2, and the eight
/// letters BC2 must add (beyond BC1's 18) are J K M Q V X Y Z. BC2 Lesson 3's published
/// "Q X Y" is therefore the single remaining-letter set "Q X V". We use Q X V (the only
/// value consistent with the sources' own stated invariant) and flag it here rather than
/// propagate a contradiction. If a future LICW guide publishes a per-lesson table that
/// disagrees, that table wins.
/// </summary>
public static class LicwCurriculum
{
    public static IReadOnlyList<CwLesson> Lessons { get; } = BuildLessons();

    private static IReadOnlyList<CwLesson> BuildLessons()
    {
        string bc1 = "Beginners Carousel 1";
        string bc2 = "Beginners Carousel 2";
        string bc3 = "Beginners Carousel 3";
        return new[]
        {
            // BC1 — 18 letters, three per lesson.
            new CwLesson("BC1-1", "BC1 Lesson 1", bc1, S("R", "E", "A")),
            new CwLesson("BC1-2", "BC1 Lesson 2", bc1, S("T", "I", "N")),
            new CwLesson("BC1-3", "BC1 Lesson 3", bc1, S("P", "S", "G")),
            new CwLesson("BC1-4", "BC1 Lesson 4", bc1, S("L", "C", "D")),
            new CwLesson("BC1-5", "BC1 Lesson 5", bc1, S("H", "O", "F")),
            new CwLesson("BC1-6", "BC1 Lesson 6", bc1, S("U", "W", "B")),

            // BC2 — the remaining letters, the numbers, punctuation, and prosigns.
            new CwLesson("BC2-1", "BC2 Lesson 1", bc2, S("K", "M", "Y")),
            new CwLesson("BC2-2", "BC2 Lesson 2", bc2, S("5", "9", ",")),
            new CwLesson("BC2-3", "BC2 Lesson 3", bc2, S("Q", "X", "V")), // source typo "Q X Y" -> Q X V (see class remarks)
            new CwLesson("BC2-4", "BC2 Lesson 4", bc2, S("7", "3", "?")),
            new CwLesson("BC2-5", "BC2 Lesson 5", bc2, S("AR", "SK", "BT")),
            new CwLesson("BC2-6", "BC2 Lesson 6", bc2, S("1", "6", ".")),
            new CwLesson("BC2-7", "BC2 Lesson 7", bc2, S("Z", "J", "/")),
            new CwLesson("BC2-8", "BC2 Lesson 8", bc2, S("2", "8", "BK")),
            new CwLesson("BC2-9", "BC2 Lesson 9", bc2, S("4", "0")),

            // BC3 — no new characters: review of all 44 plus on-air operating practice.
            new CwLesson("BC3", "BC3 — Review & On-Air", bc3, Array.Empty<string>()),
        };
    }

    private static IReadOnlyList<string> S(params string[] items) => items;

    /// <summary>
    /// The single-character (typable) items unlocked through and including the given
    /// lesson id — the set the copy trainer draws groups from. Prosigns are excluded (they
    /// are returned by <see cref="ProsignsUnlockedThrough"/>). An unknown id yields the
    /// full set.
    /// </summary>
    public static IReadOnlyList<char> CharsUnlockedThrough(string lessonId)
    {
        var result = new List<char>();
        foreach (var lesson in Lessons)
        {
            foreach (var item in lesson.NewItems)
                if (item.Length == 1) result.Add(item[0]);
            if (lesson.Id == lessonId) break;
        }
        return result;
    }

    /// <summary>The prosign names unlocked through and including the given lesson id.</summary>
    public static IReadOnlyList<string> ProsignsUnlockedThrough(string lessonId)
    {
        var result = new List<string>();
        foreach (var lesson in Lessons)
        {
            foreach (var item in lesson.NewItems)
                if (item.Length > 1) result.Add(item);
            if (lesson.Id == lessonId) break;
        }
        return result;
    }

    /// <summary>Every single-character item taught anywhere in the curriculum.</summary>
    public static IReadOnlyList<char> AllChars() =>
        Lessons.SelectMany(l => l.NewItems).Where(i => i.Length == 1).Select(i => i[0]).ToList();

    /// <summary>
    /// A small set of common on-air words, abbreviations, and prosigns for "word mode"
    /// practice once the characters are known — trained as whole sounds (head-copy). The
    /// prosigns are written in &lt;…&gt; form so the modulator keys them run-together.
    /// </summary>
    public static IReadOnlyList<string> CommonWords { get; } = new[]
    {
        "CQ", "DE", "73", "88", "TU", "R", "RST", "599", "5NN", "FB", "UR",
        "NAME", "QTH", "ANT", "RIG", "PWR", "WX", "HR", "ES", "GM", "GE",
        "AGN", "PSE", "K", "<AR>", "<SK>", "<BT>", "<BK>",
    };
}

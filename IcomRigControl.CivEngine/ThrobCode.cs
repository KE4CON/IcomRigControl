namespace IcomRigControl.CivEngine;

/// <summary>
/// Which two tones make which character in Throb and ThrobX. Tones count from 0 at the lowest. The tables
/// were taken by script from fldigi's throb.cxx (GPL-3.0-or-later).
/// </summary>
internal static class ThrobCode
{
    /// Throb's idle, and the symbol that gives the next one its second meaning.
    public static readonly (int, int) Idle = (4, 4), Shift = (3, 5);

    /// ThrobX uses these two in turn, both for a space and for idle.
    public static readonly (int, int) FirstIdleX = (5, 10), SecondIdleX = (0, 5);

    private static readonly (int, int, char)[] Throb =
    [
        (3, 4, 'A'), (0, 1, 'B'), (0, 2, 'C'), (0, 3, 'D'), (0, 4, 'F'), (0, 5, 'G'),
        (0, 6, 'H'), (2, 6, 'I'), (0, 7, 'J'), (1, 2, 'K'), (1, 3, 'L'), (1, 7, 'M'),
        (1, 4, 'N'), (4, 5, 'O'), (1, 5, 'P'), (1, 8, 'Q'), (2, 3, 'R'), (2, 4, 'S'),
        (0, 8, 'T'), (2, 5, 'U'), (7, 8, 'V'), (2, 7, 'W'), (2, 2, 'X'), (1, 1, 'Y'),
        (0, 0, 'Z'), (2, 8, '1'), (3, 6, '2'), (3, 7, '3'), (3, 8, '4'), (4, 6, '5'),
        (4, 7, '6'), (4, 8, '7'), (5, 6, '8'), (5, 7, '9'), (5, 8, '0'), (6, 7, ','),
        (6, 8, '.'), (7, 7, '\''), (6, 6, '/'), (5, 5, ')'), (3, 3, '('), (8, 8, 'E'),
        (1, 6, ' '),
    ];

    /// After a shift. fldigi sends '-' this way but shows it as '='; what was typed is shown here.
    private static readonly (int, int, char)[] Shifted = [(0, 8, '?'), (1, 7, '@'), (2, 6, '-'), (4, 4, '\n')];

    private static readonly (int, int, char)[] ThrobX =
    [
        (1, 5, 'A'), (1, 4, 'B'), (1, 6, 'C'), (1, 7, 'D'), (4, 5, 'E'), (1, 8, 'F'),
        (1, 9, 'G'), (3, 7, 'H'), (3, 5, 'I'), (1, 10, 'J'), (2, 3, 'K'), (2, 4, 'L'),
        (2, 5, 'M'), (5, 8, 'N'), (5, 9, 'O'), (2, 6, 'P'), (2, 7, 'Q'), (2, 8, 'R'),
        (5, 7, 'S'), (5, 6, 'T'), (2, 9, 'U'), (2, 10, 'V'), (3, 4, 'W'), (3, 6, 'X'),
        (3, 8, 'Y'), (3, 9, 'Z'), (0, 1, '1'), (0, 2, '2'), (0, 3, '3'), (0, 4, '4'),
        (0, 6, '5'), (0, 7, '6'), (0, 8, '7'), (0, 9, '8'), (1, 2, '9'), (1, 3, '0'),
        (3, 10, ','), (4, 6, '.'), (4, 7, '\''), (4, 8, '/'), (4, 9, ')'), (4, 10, '('),
        (6, 7, '#'), (6, 8, '"'), (6, 9, '+'), (6, 10, '-'), (7, 8, ';'), (7, 9, ':'),
        (7, 10, '?'), (8, 9, '!'), (8, 10, '@'), (9, 10, '='), (0, 10, '\n'),
    ];

    /// The characters by tone pair, lower tone first.
    public static readonly IReadOnlyDictionary<(int, int), char> Plain = ByPair(Throb), AfterShift = ByPair(Shifted), X = ByPair(ThrobX);

    private static Dictionary<(int, int), char> ByPair((int A, int B, char C)[] table) => table.ToDictionary(t => (t.A, t.B), t => t.C);

    /// The tone pairs of a message, idles included (tx_process in fldigi's throb.cxx).
    public static List<(int, int)> Encode(string text, bool extended)
    {
        const int idlesAtStart = 4;
        var plain = (extended ? X : Plain).ToDictionary(p => p.Value, p => p.Key);
        var shifted = AfterShift.ToDictionary(p => p.Value, p => p.Key);
        var symbols = new List<(int, int)>();
        bool second = false;
        void Pause(bool space)
        {
            if (!extended) { symbols.Add(space ? plain[' '] : Idle); return; }
            // The two take turns; a space is always the one an idle would not be.
            symbols.Add(second != space ? SecondIdleX : FirstIdleX);
            second = !second;
        }

        for (int i = 0; i < idlesAtStart; i++) Pause(space: false);
        foreach (char c in text.ReplaceLineEndings("\n").ToUpperInvariant())
        {
            if (!extended && shifted.TryGetValue(c, out var pair)) symbols.AddRange([Shift, pair]);
            else if (c != ' ' && plain.TryGetValue(c, out pair)) symbols.Add(pair);
            else Pause(space: true);
        }
        Pause(space: false);
        return symbols;
    }

    /// How much a character counts toward this being the right tuning. Reading one tone too high or low
    /// gives characters too, but not ones people send much.
    public static double Usual(char c) => c switch
    {
        '\0' or ' ' => 1,
        _ when "ETAOINSRHDLCU".Contains(c) => 1,
        _ when char.IsLetterOrDigit(c) => 0.8,
        _ => 0.4,
    };
}

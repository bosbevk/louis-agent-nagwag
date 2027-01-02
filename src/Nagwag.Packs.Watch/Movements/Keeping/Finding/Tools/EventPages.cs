namespace Nagwag.Packs.Watch.Movements.Keeping.Finding.Tools;

/// <summary>One page of a long answer, so none is ever too much for the AI that asked.</summary>
/// <param name="Text">The page.</param>
/// <param name="Page">Which one it is, from 1.</param>
/// <param name="Pages">How many there are.</param>
internal sealed record EventPages(string Text, int Page, int Pages)
{
    /// <summary>The most letters on a page.</summary>
    public const int MostLetters = 6000;

    /// <summary>The page with this number, or the nearest there is.</summary>
    public static EventPages Cut(IReadOnlyList<string> lines, int page)
    {
        List<string> pages = [""];
        foreach (var piece in lines.SelectMany(CutLine))
        {
            if (pages[^1].Length == 0) pages[^1] = piece;
            else if (pages[^1].Length + 1 + piece.Length <= MostLetters) pages[^1] = $"{pages[^1]}\n{piece}";
            else pages.Add(piece);
        }

        var at = Math.Clamp(page, 1, pages.Count);
        return new EventPages(pages[at - 1], at, pages.Count);
    }

    /// <summary>A line in pieces that each fit on a page.</summary>
    private static IEnumerable<string> CutLine(string line)
    {
        while (line.Length > MostLetters)
        {
            // An emoji is two characters, which stay together.
            var at = char.IsHighSurrogate(line[MostLetters - 1]) ? MostLetters - 1 : MostLetters;
            yield return line[..at];
            line = line[at..];
        }

        yield return line;
    }
}

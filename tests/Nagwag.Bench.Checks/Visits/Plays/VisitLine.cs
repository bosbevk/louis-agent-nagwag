namespace Nagwag.Bench.Checks.Visits.Plays;

/// <summary>Something that was told while a visit was played.</summary>
/// <param name="At">When.</param>
/// <param name="Reader">Who reads it.</param>
/// <param name="Text">The words.</param>
internal sealed record VisitLine(DateTimeOffset At, VisitReader Reader, string Text)
{
    /// <summary>What stands for the moment the Looking agent's short answer was there.</summary>
    public const string Answered = "answered";

    /// <summary>What gives away that a person is told of.</summary>
    private static readonly string[] OfPeople =
    [
        "man", "men", "woman", "women", "person", "people", "somebody", "child", "boy", "girl", "shirt", "jacket",
        "hoodie", "trousers", "wearing"
    ];

    /// <summary>What makes it a doubt, or says that they are gone.</summary>
    private static readonly string[] OfDoubt =
        ["maybe", "may have", "no longer", "nobody", "wasn't", "gone", "0 people"];

    /// <summary>
    /// Our own fixed words to the Manager that name the person in the chat, and those of a look that couldn't count.
    /// </summary>
    private static readonly string[] OfTheReader = ["the person was told", "told the person", "how many people"];

    /// <summary>The rows of it that tell of a person as if they were surely there.</summary>
    public IEnumerable<string> FindSurePeople() => Text.Split('\n').Where(row =>
        Has(row, OfPeople) && !OfDoubt.Concat(OfTheReader)
            .Any(word => row.Contains(word, StringComparison.OrdinalIgnoreCase)));

    private static bool Has(string row, string[] words) =>
        row.Split([' ', '.', ',', ':', ';', '·', '"']).Any(word => words.Contains(word.ToLowerInvariant()));
}

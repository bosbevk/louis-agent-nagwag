using Nagwag.Packs.Watch.People;

namespace Nagwag.Packs.Watch.Movements.Waking.Words;

/// <summary>What the program adds after the AI's own words of people who only look like some of before.</summary>
/// <param name="OnlyLooksLike">Those the words name as if they are surely the ones of before.</param>
/// <param name="AlsoSees">Those with an unsure number whom the person reads nothing of in the words.</param>
/// <param name="HasOthers">Whether there are more of either than are named here.</param>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md">the framework's ADR 0040: records for values, classes for things</seealso>
public sealed record Doubts(IReadOnlyList<SeenPerson> OnlyLooksLike, IReadOnlyList<SeenPerson> AlsoSees,
    bool HasOthers = false)
{
    /// <summary>The most people of each kind who are named, or the line is too long to read.</summary>
    private const int MostNamed = 3;

    /// <summary>
    /// Those with a sentence of their own, whatever the words say: that they may be one of before, or that they
    /// turned out to be somebody new.
    /// </summary>
    public IReadOnlyList<SeenPerson> WithOwnSentence { get; init; } = [];

    /// <summary>Everybody the person reads of in what is added.</summary>
    internal IEnumerable<SeenPerson> Named => [.. OnlyLooksLike, .. AlsoSees, .. WithOwnSentence];

    /// <summary>
    /// The doubts to add; none when the words need none. Whom the person didn't read of is looked for in all the
    /// words, since the AI they ask may tell of them. Of whoever stayed since the person read their name there is none.
    /// </summary>
    /// <param name="people">The people in the photo.</param>
    /// <param name="said">The words the person reads.</param>
    /// <param name="inFull">All the words, when those are only a part of them.</param>
    internal static Doubts? Find(IReadOnlyList<SeenPerson> people, string said, string? inFull)
    {
        var (read, all, isAlone) = (new NamesSaid(said), new NamesSaid(inFull ?? said), people.Count == 1);
        var tooSure = people.Where(person => person is { OnlyLooksAlike: true, IsStillHere: false }).Where(person =>
        {
            var words = IsRead(read, person) ? read : all;
            // Of the only one in the photo the program never says "also", as if there were two.
            var isMeant = IsRead(words, person) || (isAlone && person.IsUnsure);
            return isMeant && !words.SaysLooksLike(person, isAlone);
        }).ToList();
        var leftOut = people.Where(person => person.IsUnsure && !isAlone && !IsRead(read, person)).Except(tooSure)
            .ToList();
        var own = people.Where(person => person.HasUntoldSentence).ToList();
        if (tooSure.Count + leftOut.Count + own.Count == 0) return null;

        return new Doubts([.. tooSure.Take(MostNamed)], [.. leftOut.Take(MostNamed)],
            tooSure.Count > MostNamed || leftOut.Count > MostNamed)
        {
            WithOwnSentence = own
        };
    }

    /// <summary>Whom of these people the person reads of in these words, or in what these doubts add to them.</summary>
    /// <param name="people">The people in the photo.</param>
    /// <param name="said">The words the person reads.</param>
    /// <param name="doubts">What the program adds; none when the words need nothing.</param>
    internal static IReadOnlyList<SeenPerson> ListRead(IReadOnlyList<SeenPerson> people, string said, Doubts? doubts)
    {
        var (read, isAlone) = (new NamesSaid(said), people.Count == 1);
        return
        [
            .. people.Where(person => IsRead(read, person) ||
                                      (person.IsUnsure && read.SaysLooksLike(person, isAlone)))
                .Union(doubts?.Named ?? [])
        ];
    }

    /// <summary>
    /// Whether these words tell of this person. Clothes do for a name only where a doubt has to be told of somebody.
    /// </summary>
    private static bool IsRead(NamesSaid words, SeenPerson person) =>
        words.Has(person) || (person.IsUnsure && words.HasInClothes(person));
}

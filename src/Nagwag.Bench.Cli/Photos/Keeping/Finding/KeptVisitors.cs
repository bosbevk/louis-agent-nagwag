using System.Globalization;
using Nagwag.Bench.Cli.Photos.Keeping.Index;
using Nagwag.Bench.Cli.Photos.Keeping.Index.Seen;
using Nagwag.Packs.Watch.Movements.Keeping.Finding;

namespace Nagwag.Bench.Cli.Photos.Keeping.Finding;

/// <summary>
/// The people of one event who fit what is looked for, each over all their photos together. A reader may call the same
/// one a person on most photos and a woman on two, and that hides none of them.
/// </summary>
internal sealed class KeptVisitors
{
    private readonly EventSearch _search;
    private readonly bool _onlySure;

    /// <summary>What each was called, by the number the chat gave them, which is theirs alone in an event.</summary>
    private readonly Dictionary<int, HashSet<string>> _kinds = [];

    /// <summary>Those who were asked for by nothing but who they are and what they wear, and fit that.</summary>
    private readonly HashSet<int> _wanted;

    /// <summary>Those of this event.</summary>
    /// <param name="kept">The event.</param>
    /// <param name="search">What is looked for.</param>
    /// <param name="onlySure">Whether somebody who may be no person is left out.</param>
    public KeptVisitors(KeptEvent kept, EventSearch search, bool onlySure = false)
    {
        (_search, _onlySure) = (search, onlySure);
        var all = kept.Photos.SelectMany(ListNumbered).ToList();
        foreach (var (number, person) in all)
        {
            if (!_kinds.TryGetValue(number, out var kinds)) _kinds[number] = kinds = [];
            kinds.Add(person.Kind);
        }

        _wanted = [.. all.Where(one => search.FitsLooks(one.Person.ToWords(), _kinds[one.Number]))
            .Select(one => one.Number)];
    }

    /// <summary>The words of those who fit on this photo, a piece for each.</summary>
    public IEnumerable<string> ListOn(KeptPhoto photo) =>
        from one in ListNumbered(photo)
        let words = one.Person.ToWords()
        where _wanted.Contains(one.Number) || _search.FitsSomebody(words, _kinds[one.Number])
        select words.ReplaceLineEndings("; ").Trim();

    /// <summary>Everybody on this photo who has a number.</summary>
    private IEnumerable<(int Number, KeptPerson Person)> ListNumbered(KeptPhoto photo) =>
        from reading in photo.Readings
        from person in reading.Story?.Persons ?? []
        where !(_onlySure && person.MayBeAnimal)
        let number = ReadNumber(person.Name)
        where number is not null
        select (number.Value, person);

    /// <summary>The number in "woman 2"; none when they had none.</summary>
    private static int? ReadNumber(string? name) =>
        int.TryParse(name?.Split(' ')[^1], NumberStyles.None, CultureInfo.InvariantCulture, out var number)
            ? number
            : null;
}

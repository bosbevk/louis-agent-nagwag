using Nagwag.Packs.Watch.Reading.People;

namespace Nagwag.Packs.Watch.People;

/// <summary>
/// The one place that numbers people. The count runs on over the whole chat, whatever they are called, and no number
/// is given twice. It is kept in memory alone, so all of it is gone when the chat ends.
/// </summary>
/// <remarks>
/// A model only says whom somebody looks like. Whether they keep that number is decided here, and in doubt they are
/// new.
/// </remarks>
/// <param name="limits">How many are remembered.</param>
public sealed class PeopleInThisChat(PeopleLimits limits)
{
    /// <summary>How many choices have to say something, or somebody could be taken for almost anybody.</summary>
    private const int LeastTelling = 2;

    /// <summary>Held for each look at it and each change, since two pictures may be read at once.</summary>
    private readonly Lock _gate = new();

    /// <summary>Those who can be known again, as they looked at first, the one not seen for longest in front.</summary>
    private readonly List<ListedPerson> _remembered = [];

    /// <summary>What each number was given with, the first being 1. Those who are forgotten are in it too.</summary>
    private readonly List<PersonWord> _given = [];

    /// <summary>The numbers the person read.</summary>
    private readonly HashSet<int> _told = [];

    /// <summary>Those who are remembered now, by their numbers, to send along with the next picture.</summary>
    public IReadOnlyList<ListedPerson> List()
    {
        lock (_gate) return [.. _remembered.OrderBy(person => person.Number)];
    }

    /// <summary>Whether somebody was given just this name in this chat.</summary>
    public bool HasGiven(PersonWord word, int number)
    {
        lock (_gate) return number >= 1 && number <= _given.Count && _given[number - 1] == word;
    }

    /// <summary>The person read this name. Until then nobody is told of as somebody who looks like them.</summary>
    public void NoteTold(SeenPerson person)
    {
        lock (_gate) _told.Add(person.Number);
    }

    /// <summary>Gives everybody this picture lists their number, from left to right.</summary>
    /// <param name="look">What its reader said.</param>
    /// <param name="sent">The list that went along with that very picture.</param>
    public IReadOnlyList<SeenPerson> Name(LookReading look, IReadOnlyList<ListedPerson> sent)
    {
        lock (_gate)
        {
            // Before anybody new is remembered, or whoever is seen again could be forgotten for them.
            var known = look.Persons.Select(person => FindAgain(person, look, sent)).ToList();
            foreach (var again in known.OfType<ListedPerson>())
            {
                _remembered.Remove(again);
                _remembered.Add(again);
            }

            return
            [
                .. look.Persons.Zip(known, (person, again) => again is null
                    ? GiveNew(person)
                    : new SeenPerson(again.Number, again.Word, person.Looks, IsAgain: _told.Contains(again.Number)))
            ];
        }
    }

    /// <summary>Whose number this person keeps; none when anything speaks against it, which makes them new.</summary>
    private ListedPerson? FindAgain(DescribedPerson person, LookReading look, IReadOnlyList<ListedPerson> sent)
    {
        // In a picture with writing meant for the reader nobody keeps a number.
        if (look.Reading.WritingToYou || person.Like is not { } number) return null;
        // One person can't be in a picture twice, so nobody knows which of the two it would be.
        if (look.Persons.Count(other => other.Like == number) > 1) return null;
        if (sent.All(listed => listed.Number != number)) return null;

        if (_remembered.Find(listed => listed.Number == number) is not { } known) return null;
        // Who was only a person may turn out a man. The other way round the picture is too poor to go by.
        if (known.Word != person.Word && known.Word is not PersonWord.Person) return null;

        return person.Looks.CountTelling() >= LeastTelling && person.Looks.SpeakFor(known.Looks) ? known : null;
    }

    /// <summary>Gives somebody the next number, and remembers them if there is enough to know them by.</summary>
    private SeenPerson GiveNew(DescribedPerson person)
    {
        _given.Add(person.Word);
        var number = _given.Count;
        if (person.Looks.CountTelling() >= LeastTelling)
        {
            _remembered.Add(new ListedPerson(number, person.Word, person.Looks));
            if (_remembered.Count > limits.Most) _remembered.RemoveAt(0);
        }

        return new SeenPerson(number, person.Word, person.Looks, IsAgain: false);
    }
}

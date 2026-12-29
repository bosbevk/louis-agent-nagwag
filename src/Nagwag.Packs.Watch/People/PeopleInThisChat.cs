using Nagwag.Packs.Watch.Reading.People;

namespace Nagwag.Packs.Watch.People;

/// <summary>
/// The one place that numbers people. The count runs on over the whole chat, whatever they are called, and no number
/// is given twice. It is kept in memory alone, so all of it is gone when the chat ends.
/// </summary>
/// <remarks>
/// A model only says whom somebody looks like. Whether they keep that number is decided here, and whether that is sure.
/// A number that only the easier rules let them keep is unsure until the person was told so of somebody with these
/// looks, and anybody they don't speak for is new.
/// </remarks>
/// <param name="limits">How many are remembered.</param>
public sealed class PeopleInThisChat(PeopleLimits limits)
{
    /// <summary>How many choices have to say something for somebody to be remembered.</summary>
    private const int LeastTellingRemembered = 1;

    /// <summary>
    /// How many choices of a new picture have to say something to know somebody again, or they could be taken for
    /// almost anybody. A sure number asks as many of the picture of before.
    /// </summary>
    private const int LeastTellingAgain = 2;

    /// <summary>Held for each look at it and each change, since two pictures may be read at once.</summary>
    private readonly Lock _gate = new();

    /// <summary>Those who can be known again, as they looked at first, the one not seen for longest in front.</summary>
    private readonly List<ListedPerson> _remembered = [];

    /// <summary>
    /// What each number was given with, the first being 1. Those who are forgotten are in it too, and none stands for
    /// one that was given for a single photo.
    /// </summary>
    private readonly List<PersonWord?> _given = [];

    /// <summary>The numbers the person read.</summary>
    private readonly HashSet<int> _told = [];

    /// <summary>
    /// How somebody unsure looked when the person was last told of them, by the number: one for each who is remembered.
    /// </summary>
    private readonly Dictionary<int, ListedPerson> _toldUnsure = [];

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

    /// <summary>
    /// The person read this name. Until then nobody is told of as somebody who looks like them, and an unsure number
    /// stays unsure however often the same looks come back.
    /// </summary>
    public void NoteTold(SeenPerson person)
    {
        lock (_gate)
        {
            _told.Add(person.Number);
            if (person.IsUnsure && _remembered.Exists(listed => listed.Number == person.Number))
                _toldUnsure[person.Number] = new ListedPerson(person.Number, person.ReadAs, person.Looks);
        }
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
            foreach (var (listed, _) in known.OfType<(ListedPerson, bool)>())
            {
                _remembered.Remove(listed);
                _remembered.Add(listed);
            }

            return
            [
                .. look.Persons.Zip(known, (person, again) => again is var (listed, isSure)
                    ? new SeenPerson(listed.Number, listed.Word, person.Looks, IsAgain: _told.Contains(listed.Number),
                        IsUnsure: !isSure) { ReadAs = person.Word }
                    : GiveNew(person))
            ];
        }
    }

    /// <summary>
    /// Gives everybody this picture lists a new number, from left to right, for a photo that was read without the
    /// list. Nobody is held against them later, and their names are for that photo alone.
    /// </summary>
    public IReadOnlyList<SeenPerson> NameAlone(LookReading look)
    {
        lock (_gate)
        {
            return
            [
                .. look.Persons.Select(person =>
                {
                    _given.Add(null);
                    return new SeenPerson(_given.Count, person.Word, person.Looks, IsAgain: false);
                })
            ];
        }
    }

    /// <summary>
    /// Whose number this person keeps, and whether that is sure; none when anything speaks against it, which makes them
    /// new.
    /// </summary>
    private (ListedPerson Listed, bool IsSure)? FindAgain(DescribedPerson person, LookReading look,
        IReadOnlyList<ListedPerson> sent)
    {
        // In a picture with writing meant for the reader nobody keeps a number.
        if (look.Reading.WritingToYou || person.Like is not { } number) return null;
        // One person can't be in a picture twice, so nobody knows which of the two it would be.
        if (look.Persons.Count(other => other.Like == number) > 1) return null;
        if (sent.All(listed => listed.Number != number)) return null;

        if (_remembered.Find(listed => listed.Number == number) is not { } known) return null;
        if (!MayKeep(known.Word, person.Word)) return null;
        if (person.Looks.CountTelling() < LeastTellingAgain) return null;

        if (!person.Looks.SpeakFor(known.Looks, isNearAllowed: true)) return null;

        // Somebody who looks like the one the person was told of is no news, however poor the first picture was.
        var wasTold = _toldUnsure.TryGetValue(number, out var told) && IsSure(told, person);
        return (known, wasTold || IsSure(known, person));
    }

    /// <summary>
    /// Whether somebody who was called this may keep the number when called that now. A person may turn out a man, and
    /// a man may be read too poorly for more than a person. A man never turns out a woman.
    /// </summary>
    private static bool MayKeep(PersonWord before, PersonWord now) =>
        before == now || before is PersonWord.Person || now is PersonWord.Person;

    /// <summary>Whether they keep the number without any of the easier rules.</summary>
    private static bool IsSure(ListedPerson known, DescribedPerson person) =>
        (known.Word == person.Word || known.Word is PersonWord.Person) &&
        known.Looks.CountTelling() >= LeastTellingAgain &&
        person.Looks.SpeakFor(known.Looks, isNearAllowed: false);

    /// <summary>Gives somebody the next number, and remembers them if there is enough to know them by.</summary>
    private SeenPerson GiveNew(DescribedPerson person)
    {
        _given.Add(person.Word);
        var number = _given.Count;
        if (person.Looks.CountTelling() >= LeastTellingRemembered)
        {
            _remembered.Add(new ListedPerson(number, person.Word, person.Looks));
            if (_remembered.Count > limits.Most)
            {
                _toldUnsure.Remove(_remembered[0].Number);
                _remembered.RemoveAt(0);
            }
        }

        return new SeenPerson(number, person.Word, person.Looks, IsAgain: false);
    }
}

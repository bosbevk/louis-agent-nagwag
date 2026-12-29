using Nagwag.Packs.Watch.People.Knowing;
using Nagwag.Packs.Watch.Reading.Form;
using Nagwag.Packs.Watch.Reading.People;

namespace Nagwag.Packs.Watch.People;

/// <summary>
/// The one place that numbers people. The count runs on over the whole chat, whatever they are called, and no number
/// is given twice. It is kept in memory alone, so all of it is gone when the chat ends.
/// </summary>
/// <remarks>
/// It knows who of a visit is here now. A model only says whom somebody looks like, and whether they keep that number
/// is decided here: a doubt keeps it, unsurely, and only a reason in the picture makes somebody new.
/// </remarks>
/// <param name="limits">How many are remembered.</param>
public sealed class PeopleInThisChat(PeopleLimits limits)
{
    /// <summary>Held for each look at it and each change, since two pictures may be read at once.</summary>
    private readonly Lock _gate = new();

    /// <summary>Those who are remembered, the one not seen for longest in front.</summary>
    private readonly List<KnownPerson> _known = [];

    /// <summary>
    /// What each number was given with, the first being 1. Those who are forgotten are in it too, and none stands for
    /// one that was given for a single photo.
    /// </summary>
    private readonly List<PersonWord?> _given = [];

    /// <summary>The numbers the person read.</summary>
    private readonly HashSet<int> _told = [];

    /// <summary>Those who came while others of the visit were known, until the person was told of them.</summary>
    private readonly HashSet<int> _cameUnheard = [];

    /// <summary>Those who can be known by their looks, by their numbers, to send along with the next picture.</summary>
    public IReadOnlyList<ListedPerson> List()
    {
        lock (_gate)
            return
            [
                .. _known.Select(person => person.First).Where(person => person.Looks.CountTelling() > 0)
                    .OrderBy(person => person.Number)
            ];
    }

    /// <summary>Whether somebody was given just this name in this chat.</summary>
    public bool HasGiven(PersonWord word, int number)
    {
        lock (_gate) return number >= 1 && number <= _given.Count && _given[number - 1] == word;
    }

    /// <summary>Another visit begins, so nobody is here until a picture shows them.</summary>
    public void BeginVisit()
    {
        lock (_gate)
        {
            foreach (var person in _known) person.Leave(Whereabouts.Earlier);
            _cameUnheard.Clear();
        }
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
            _cameUnheard.Remove(person.Number);
            _known.Find(known => known.First.Number == person.Number)?.NoteTold(person);
        }
    }

    /// <summary>
    /// The program told the person how many a picture shows, and named nobody. It would only say the same at every
    /// look, so nobody in it is news any more while they stay.
    /// </summary>
    public void NoteCounted(IReadOnlyList<SeenPerson> people)
    {
        lock (_gate)
        {
            foreach (var person in people)
            {
                _cameUnheard.Remove(person.Number);
                _known.Find(known => known.First.Number == person.Number)?.NoteDoubt(person);
            }
        }
    }

    /// <summary>Gives everybody this picture lists their number, from left to right.</summary>
    /// <param name="look">What its reader said.</param>
    /// <param name="sent">The list that went along with that very picture.</param>
    public IReadOnlyList<SeenPerson> Name(LookReading look, IReadOnlyList<ListedPerson> sent)
    {
        lock (_gate)
        {
            var hadPeople = _known.Exists(person => person.Whereabouts is not Whereabouts.Earlier);
            var kept = new PhotoMatch(look, _known, sent.Select(person => person.Number).ToHashSet()).Match();
            var inPicture = new List<KnownPerson>();
            var seen = new List<SeenPerson>();
            foreach (var (at, (known, isUnsure)) in kept.Index())
            {
                var described = look.Persons[at];
                var person = known ?? GiveNew(described);
                if (hadPeople && known is not { Whereabouts: Whereabouts.Here })
                    _cameUnheard.Add(person.First.Number);
                person.See(described, PhotoMatch.AreaOf(look, at));
                inPicture.Add(person);
                seen.Add(Show(person, described, isUnsure));
            }

            if (ShowsEverybody(look))
            {
                foreach (var gone in _known.Except(inPicture).Where(one => one.Whereabouts is Whereabouts.Here))
                    gone.Leave(Whereabouts.Gone);
            }

            Remember(inPicture);
            return seen;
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
    /// Whether a picture clearly shows everybody who is there, so whoever isn't in it has gone: its reader's count and
    /// its list agree, and nobody in it was seen poorly.
    /// </summary>
    private static bool ShowsEverybody(LookReading look) =>
        !look.Reading.WritingToYou && !look.Persons.Any(KnownPerson.IsPoor) &&
        (look.Reading.People, look.Persons.Count) is
        (PeopleSeen.None, 0) or (PeopleSeen.One, 1) or (PeopleSeen.MoreThanOne, > 1);

    /// <summary>Somebody of a picture, as the turn hears of them.</summary>
    private SeenPerson Show(KnownPerson person, DescribedPerson described, bool isUnsure)
    {
        var (number, word, _) = person.First;
        return new SeenPerson(number, word, described.Looks, IsAgain: _told.Contains(number), isUnsure)
        {
            ReadAs = described.Word,
            CameUnheard = _cameUnheard.Contains(number),
            IsStillHere = person.WasToldHere && !isUnsure
        };
    }

    /// <summary>Gives somebody the next number.</summary>
    private KnownPerson GiveNew(DescribedPerson person)
    {
        _given.Add(person.Word);
        return new KnownPerson(new ListedPerson(_given.Count, person.Word, person.Looks));
    }

    /// <summary>
    /// Puts those of a picture last, and forgets whoever wasn't seen for longest while there are too many.
    /// </summary>
    private void Remember(IReadOnlyList<KnownPerson> inPicture)
    {
        _known.RemoveAll(inPicture.Contains);
        _known.AddRange(inPicture);
        if (_known.Count > limits.Most) _known.RemoveRange(0, _known.Count - limits.Most);
    }
}

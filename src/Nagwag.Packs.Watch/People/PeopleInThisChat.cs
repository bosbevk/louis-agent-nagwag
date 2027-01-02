using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Packs.Watch.People.Knowing;
using Nagwag.Packs.Watch.Reading.First;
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

    /// <summary>What each number was given with, the first being 1. Those who are forgotten are in it too.</summary>
    private readonly List<PersonWord> _given = [];

    /// <summary>The numbers the person read.</summary>
    private readonly HashSet<int> _told = [];

    /// <summary>Those who came while others of the visit were known, until the person was told of them.</summary>
    private readonly HashSet<int> _cameUnheard = [];

    /// <summary>Those called somebody else once, who have no number until a second picture says more.</summary>
    private readonly List<Stranger> _waiting = [];

    /// <summary>Those of the last picture who may as well be an animal, to tell the person of each only once.</summary>
    private List<Stranger> _unclear = [];

    /// <summary>Those who can be known by their looks, by their numbers, to send along with the next picture.</summary>
    public IReadOnlyList<ListedPerson> List()
    {
        lock (_gate)
            return
            [
                .. _known.Where(person => !person.AreLooksUnsettled).Select(person => person.First)
                    .Where(person => person.Looks.CountTelling() > 0)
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
            _waiting.Clear();
            _unclear.Clear();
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
            person.Stranger?.NoteTold();
            if (person.Number is not { } number) return;

            _told.Add(number);
            _cameUnheard.Remove(number);
            _known.Find(known => known.First.Number == number)?.NoteTold(person);
        }
    }

    /// <summary>
    /// The person got these names with a photo they asked for, so nobody of them is new on the next one. For the watch
    /// that tells nobody: whoever it has yet to tell them of stays news, or an answer could keep an arrival quiet.
    /// </summary>
    public void NoteShown(IReadOnlyList<SeenPerson> people)
    {
        lock (_gate) _told.UnionWith(people.Select(person => person.Number).OfType<int>());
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
                person.Stranger?.NoteTold();
                if (person.Number is not { } number) continue;

                _cameUnheard.Remove(number);
                _known.Find(known => known.First.Number == number)?.NoteDoubt(person);
            }
        }
    }

    /// <summary>
    /// Gives everybody this picture lists their number, from left to right. Two pictures that are read at once are
    /// named one after the other, the last against the numbers the first one gave, so nobody in both gets two.
    /// </summary>
    /// <param name="look">What its reader said.</param>
    /// <param name="sent">The list that went along with that very picture.</param>
    /// <param name="keepsMissed">
    /// Whether whoever a clear picture misses stays here all the same, until <see cref="NoteGone"/> says otherwise.
    /// </param>
    /// <param name="mayBeMore">Whether anybody else counted more people in it than the reader did.</param>
    public IReadOnlyList<SeenPerson> Name(LookReading look, IReadOnlyList<ListedPerson> sent, bool keepsMissed = false,
        bool mayBeMore = false)
    {
        lock (_gate)
        {
            var hadPeople = _known.Exists(person => person.Whereabouts is not Whereabouts.Earlier);
            // Only the watch keeps whoever is missed, and its photos follow each other within seconds.
            var match = new PhotoMatch(look, _known, sent.Select(person => person.Number).ToHashSet(), mayBeMore,
                followsTheLast: keepsMissed);
            var placings = new SecondPhoto(look, match, _known, _waiting).Decide();
            var inPicture = new List<KnownPerson>();
            var seen = new List<SeenPerson>();
            var unclear = new List<Stranger>();
            foreach (var (at, placing) in placings.Index())
            {
                var described = look.Persons[at];
                var area = PhotoMatch.AreaOf(look, at);
                if (described.IsUnclear)
                {
                    // Nothing tells one from another, so they are the same ones in the same order.
                    var one = _unclear.ElementAtOrDefault(unclear.Count) ?? new Stranger(described, mayBe: []);
                    unclear.Add(one);
                    seen.Add(ShowWaiting(one, described) with
                    {
                        MayBeAnimal = true,
                        Where = WhereIs(area),
                        Why = placing.Why
                    });
                    continue;
                }

                if (placing.Waits)
                {
                    placing.Stranger!.Seen.See(described, area, isInUnsettledLight: look.IsLightUnsettled);
                    seen.Add(ShowWaiting(placing.Stranger, described) with { Where = WhereIs(area) });
                    continue;
                }

                var person = placing.Known ?? GiveNew(described, placing.Stranger, look.IsLightUnsettled);
                if (hadPeople && placing.Known is not { Whereabouts: Whereabouts.Here })
                    _cameUnheard.Add(person.First.Number);
                person.See(described, area, placing.IsUnsure, look.IsLightUnsettled);
                inPicture.Add(person);
                seen.Add(Show(person, described, placing));
            }

            _unclear = unclear;
            var showsEverybody = ShowsEverybody(look);
            KeepWaiting(placings, missedAreGone: !keepsMissed && showsEverybody);
            if (showsEverybody)
            {
                // Whoever may be the one who waits may still be here.
                foreach (var missed in _known.Except(inPicture).Except(_waiting.SelectMany(one => one.MayBe))
                             .Where(one => one.Whereabouts is Whereabouts.Here))
                {
                    if (keepsMissed) missed.Miss();
                    else missed.Leave(Whereabouts.Gone);
                }
            }

            Remember(inPicture);
            return seen;
        }
    }

    /// <summary>
    /// A photo since the last look showed nobody. Whoever comes in plainly other clothes is then somebody new.
    /// </summary>
    internal void NoteNobody()
    {
        lock (_gate) _known.ForEach(person => person.NoteNobody());
    }

    /// <summary>Whoever has this number has gone, or whoever waits for one and is this one.</summary>
    internal void NoteGone(int? number, Stranger? stranger)
    {
        lock (_gate)
        {
            _known.Find(one => one.First.Number == number)?.Leave(Whereabouts.Gone);
            if (stranger is not null) _waiting.Remove(stranger);
        }
    }

    /// <summary>
    /// Keeps those who wait after this picture. One it should have shown has left when whoever it misses has, and one
    /// who has a number now waits no more.
    /// </summary>
    private void KeepWaiting(IReadOnlyList<Placing> placings, bool missedAreGone)
    {
        var inPicture = placings.Select(placing => placing.Stranger).OfType<Stranger>().ToList();
        _waiting.RemoveAll(one => missedAreGone || inPicture.Contains(one));
        _waiting.AddRange(placings.Where(placing => placing.Waits).Select(placing => placing.Stranger!));
    }

    /// <summary>Which part of the picture this place is in; none when there is no place.</summary>
    private static FirstPlace? WhereIs(ViewArea? area) => (area?.Left + area?.Width / 2) switch
    {
        null => null,
        < 1.0 / 3 => FirstPlace.Left,
        > 2.0 / 3 => FirstPlace.Right,
        _ => FirstPlace.Middle
    };

    /// <summary>
    /// Whether a picture clearly shows everybody who is there, so whoever isn't in it has gone: its reader's count and
    /// its list agree, and nobody in it was seen poorly or may be an animal.
    /// </summary>
    internal static bool ShowsEverybody(LookReading look) =>
        !look.Reading.WritingToYou && !look.Persons.Any(person => person.IsUnclear || KnownPerson.IsPoor(person)) &&
        (look.Reading.People, look.Persons.Count) is
        (PeopleSeen.None, 0) or (PeopleSeen.One, 1) or (PeopleSeen.MoreThanOne, > 1);

    /// <summary>Somebody of a picture, as the turn hears of them.</summary>
    private SeenPerson Show(KnownPerson person, DescribedPerson described, Placing placing)
    {
        var (number, word, _) = person.First;
        var waited = placing is { Known: null, Stranger: { WasTold: true } stranger } ? stranger : null;
        return new SeenPerson(number, word, described.Looks, IsAgain: _told.Contains(number), placing.IsUnsure)
        {
            ReadAs = described.Word,
            Posture = described.Posture,
            CameUnheard = _cameUnheard.Contains(number),
            IsStillHere = person.WasToldHere && !placing.IsUnsure,
            HasWaited = waited is not null,
            IsNot = waited?.TellMayBe(),
            Stranger = placing.Stranger,
            Why = placing.Why
        };
    }

    /// <summary>Somebody of a picture who has no number yet, which is news until the person was told of them.</summary>
    private static SeenPerson ShowWaiting(Stranger stranger, DescribedPerson described) =>
        new(Number: null, stranger.Word, described.Looks, IsAgain: false)
        {
            ReadAs = described.Word,
            Posture = described.Posture,
            CameUnheard = !stranger.WasTold,
            MayBe = stranger.TellMayBe(),
            Stranger = stranger,
            Why = NumberReason.Waits
        };

    /// <summary>Gives somebody the next number. Whoever waited for it keeps the clearer word of the two.</summary>
    private KnownPerson GiveNew(DescribedPerson person, Stranger? waited, bool isLightUnsettled)
    {
        var word = person.Word is PersonWord.Person && waited is not null ? waited.Word : person.Word;
        _given.Add(word);
        return new KnownPerson(new ListedPerson(_given.Count, word, person.Looks), isLightUnsettled);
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

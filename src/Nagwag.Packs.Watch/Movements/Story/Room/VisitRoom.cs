using Nagwag.Packs.Watch.Movements.Story.Room.Choices;
using Nagwag.Packs.Watch.Movements.Story.Room.Members;
using Nagwag.Packs.Watch.Movements.Story.Room.Telling;
using Nagwag.Packs.Watch.People;
using Nagwag.Packs.Watch.Reading.People;
using Nagwag.Packs.Watch.Reading.Story;
using Nagwag.Packs.Watch.Reading.Story.Asking;
using Nagwag.Packs.Watch.Reading.Story.Choices;

namespace Nagwag.Packs.Watch.Movements.Story.Room;

/// <summary>
/// The memory of one visit: who and what is there, what each did, and what the person was told. Each look is held
/// against it, and code alone says what changed. It is kept in memory, and no larger after hours than its limits.
/// </summary>
/// <remarks>
/// A step waits as untold until somebody says that it was told, so a look that fails or an AI that says nothing loses
/// nothing. People get their numbers where the whole chat does, so there is one place that knows who somebody is.
/// </remarks>
/// <param name="people">Gives people their numbers.</param>
/// <param name="limits">How much is remembered.</param>
public sealed class VisitRoom(PeopleInThisChat people, RoomLimits limits)
{
    /// <summary>How many clear looks in a row must miss an animal or a thing, since one forgets them easily.</summary>
    private const int MissedWhenGone = 2;

    /// <summary>Held for each look at it and each change, since the person may ask while a photo is read.</summary>
    private readonly Lock _gate = new();

    private readonly List<RoomMember> _members = [];
    private readonly List<RoomStep> _untold = [];
    private readonly List<(DateTimeOffset At, string Said)> _told = [];
    private RoomLook? _last;
    private (DateTimeOffset At, string Words)? _changed;
    private bool _hasWriting;

    /// <summary>The most people that were noted since a picture last showed everybody.</summary>
    private int _counted;

    /// <summary>The number of the newest animal or thing.</summary>
    private int _others;

    /// <summary>The animals and things that are known, to send along with the next picture.</summary>
    public IReadOnlyList<ListedOther> ListOthers()
    {
        lock (_gate)
        {
            return
            [
                .. from member in _members
                   where member.Other is not null
                   orderby member.Number
                   let other = member.Other
                   select new ListedOther(member.Number, other.Kind, member.Name.What, other.Colour, other.Size)
            ];
        }
    }

    /// <summary>Holds what a look shows against what is known, and gives all that the person wasn't told of.</summary>
    /// <param name="reading">What the reader said of the picture.</param>
    /// <param name="at">When it was taken, in UTC.</param>
    /// <param name="sentPeople">The list of people that went along with it.</param>
    /// <param name="sentOthers">The list of animals and things that did.</param>
    public RoomLook Take(StoryReading reading, DateTimeOffset at, IReadOnlyList<ListedPerson> sentPeople,
        IReadOnlyList<ListedOther> sentOthers)
    {
        lock (_gate)
        {
            var kept = reading.WritingToYou ? LeaveOutWords(reading) : reading;
            var look = kept.ToLook();
            var seen = people.Name(look, sentPeople);
            TakePeople(kept, at, seen, PeopleInThisChat.ShowsEverybody(look));
            TakeOthers(kept, at, sentOthers.Select(other => other.Number).ToHashSet());
            TakeTheRest(kept, at);
            Forget();
            return _last = new RoomLook(at, reading, seen, [.. _untold]);
        }
    }

    /// <summary>The person was told what this look left untold, in these words.</summary>
    public void NoteTold(RoomLook look, string said, DateTimeOffset at)
    {
        lock (_gate)
        {
            // What a later look added wasn't in those words.
            _untold.RemoveAll(look.Untold.Contains);
            var names = new NamesSaid(said);
            foreach (var person in look.People.Where(names.Has)) people.NoteTold(person);

            _told.Add((at, said));
            if (_told.Count > limits.Told) _told.RemoveAt(0);
        }
    }

    /// <summary>
    /// The story so far, short enough to go along with each look; empty before the first. It holds a model's words, so
    /// it goes to an AI only in a frame.
    /// </summary>
    /// <param name="tellTime">Writes a time as the person reads times.</param>
    public string TellStory(Func<DateTimeOffset, string> tellTime)
    {
        lock (_gate)
            return new StoryTeller(tellTime, limits.StoryLetters).Tell(_last, _members, _changed, _told);
    }

    /// <summary>
    /// The reading without a word of the model's own. Writing in the picture may have given it those, and here they
    /// would go along with every later look. A mere thing is known by such a word alone, so none is kept.
    /// </summary>
    private static StoryReading LeaveOutWords(StoryReading reading) => reading with
    {
        Persons = [.. reading.Persons.Select(person => person with { Does = "", Holds = null })],
        Others =
        [
            .. from other in reading.Others
               where other.Kind is not OtherKind.Thing
               select other with { Name = "", Does = "" }
        ],
        Changed = "",
        CannotSee = ""
    };

    private void TakePeople(StoryReading reading, DateTimeOffset at, IReadOnlyList<SeenPerson> seen, bool isEverybody)
    {
        foreach (var (index, person) in seen.Index())
        {
            var known = _members.Find(one => one.Other is null && one.Number == person.Number);
            See(known, () => new RoomMember(person.Number, MemberName.NameOf(person), other: null,
                    Sighting.SightingOf(reading.Persons[index]), at), Sighting.SightingOf(reading.Persons[index]), at,
                isUnsure: person is { OnlyLooksAlike: true, IsStillHere: false }, isNewDoubt: person.IsUnsure);
        }

        if (isEverybody)
        {
            var numbers = seen.Select(person => person.Number).ToHashSet();
            LeaveAll(at, one => one.Other is null && !numbers.Contains(one.Number));
        }

        // Those who are listed are told of one by one.
        if (reading.MostPeople > Math.Max(_counted, reading.Persons.Count))
            Note(null, at, StepKind.MorePeople, CountWords.Tell(reading.MostPeople), mustBeTold: true);
        _counted = isEverybody ? reading.Persons.Count : Math.Max(_counted, reading.MostPeople);
    }

    private void TakeOthers(StoryReading reading, DateTimeOffset at, IReadOnlySet<int> sent)
    {
        List<RoomMember> known = [.. _members.Where(one => one.Other is not null)];
        var seen = new HashSet<RoomMember>();
        foreach (var (index, (member, isUnsure)) in new OthersMatch(known, sent).Match(reading.Others).Index())
        {
            var other = reading.Others[index];
            var isNewDoubt = isUnsure && member is { WasDoubted: false };
            seen.Add(See(member, () => new RoomMember(++_others, NameNew(other), other, Sighting.SightingOf(other), at),
                Sighting.SightingOf(other), at, isUnsure, isNewDoubt));
            if (member?.Learn(other) is true)
                member.Name = MemberName.NameOf(member.Other!, _members.Where(one => one != member).Select(NameOf));
        }

        // An answer that isn't whole, or that can't make out the picture, may have left it out.
        if (reading.MayBeMore || reading.WritingToYou || reading.Count is null) return;

        foreach (var missed in known.Where(one => one.Presence is Presence.Here && !seen.Contains(one))) missed.Miss();
        LeaveAll(at, one => one.Missed >= MissedWhenGone);

        MemberName NameNew(StoryOther other) => MemberName.NameOf(other, _members.Select(NameOf));

        static MemberName NameOf(RoomMember member) => member.Name;
    }

    /// <summary>What a look says of no one in particular.</summary>
    private void TakeTheRest(StoryReading reading, DateTimeOffset at)
    {
        if (reading.Changed.Length > 0)
        {
            if (ComparedWords.SayMore(reading.Changed, _changed?.Words ?? ""))
                Note(null, at, StepKind.StandsOpen, reading.Changed, mustBeTold: false);
            _changed = (at, reading.Changed);
        }

        if (reading.WritingToYou && !_hasWriting) Note(null, at, StepKind.WritingToYou, "", mustBeTold: true);
        _hasWriting = reading.WritingToYou;
    }

    /// <summary>
    /// One is in this look: notes all that is new of them. A doubt is noted once, and goes with their coming when that
    /// is news as well.
    /// </summary>
    private RoomMember See(RoomMember? known, Func<RoomMember> create, Sighting now, DateTimeOffset at, bool isUnsure,
        bool isNewDoubt)
    {
        var member = known ?? create();
        member.IsUnsure = isUnsure;
        if (known is null)
        {
            _members.Add(member);
            Note(member, at, StepKind.Came, StateWords.Tell(now), member.Matters);
        }
        else
        {
            var steps = member.See(now, at);
            var hasDoubt = steps is [(StepKind.CameBack, _), ..] || _untold.Exists(step =>
                step.Who == member.Name.Tell() && step.Kind is StepKind.Came or StepKind.CameBack or StepKind.Unsure);
            if (isNewDoubt && !hasDoubt) Note(member, at, StepKind.Unsure, "", member.Matters);
            foreach (var (kind, words) in steps)
                Note(member, at, kind, words, kind is StepKind.CameBack && member.Matters);
        }

        member.WasDoubted |= isUnsure;
        return member;
    }

    /// <summary>These of the ones who are there aren't any more.</summary>
    private void LeaveAll(DateTimeOffset at, Predicate<RoomMember> isGone)
    {
        foreach (var member in _members.Where(one => one.Presence is Presence.Here && isGone(one)))
            Note(member, at, member.Leave(), "", member.Matters);
    }

    /// <summary>Keeps a step for the person, and for the story of the one it is about.</summary>
    private void Note(RoomMember? member, DateTimeOffset at, StepKind kind, string words, bool mustBeTold)
    {
        var step = new RoomStep(at, kind, member?.Name.Tell() ?? "", words)
        {
            IsOfAPerson = member is { Other: null },
            IsUnsure = member is { IsUnsure: true },
            MustBeTold = mustBeTold
        };
        member?.Note(step, limits.Steps);
        _untold.Add(step);
        if (_untold.Count > limits.Untold) _untold.RemoveAt(Math.Max(_untold.FindIndex(one => !one.MustBeTold), 0));
    }

    /// <summary>Forgets whoever went longest ago while there are too many.</summary>
    private void Forget()
    {
        while (_members.Count > limits.Members)
        {
            _members.Remove(_members
                .OrderBy(one => one.Presence is Presence.Here)
                .ThenBy(one => one.LastSeenAt)
                .First());
        }
    }
}

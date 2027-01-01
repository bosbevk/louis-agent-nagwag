using Nagwag.Packs.Watch.Movements.Story.Room.AtOnce;
using Nagwag.Packs.Watch.Movements.Story.Room.Choices;
using Nagwag.Packs.Watch.Movements.Story.Room.Crowds;
using Nagwag.Packs.Watch.Movements.Story.Room.Doubts;
using Nagwag.Packs.Watch.Movements.Story.Room.Maybe;
using Nagwag.Packs.Watch.Movements.Story.Room.Members;
using Nagwag.Packs.Watch.Movements.Story.Room.Telling;
using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Plain;
using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Grounds;
using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Taking;
using Nagwag.Packs.Watch.Movements.Story.Room.Ways;
using Nagwag.Packs.Watch.People;
using Nagwag.Packs.Watch.Reading.People;
using Nagwag.Packs.Watch.Reading.Story;
using Nagwag.Packs.Watch.Reading.Story.Asking;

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
    /// <summary>
    /// How many clear looks in a row must miss somebody or something. A reader leaves out whoever is half hidden, and
    /// forgets animals and things easily.
    /// </summary>
    private const int MissedWhenGone = 2;

    /// <summary>Held for each look at it and each change, since the person may ask while a photo is read.</summary>
    private readonly Lock _gate = new();

    private readonly List<RoomMember> _members = [];
    private readonly UntoldSteps _untold = new(limits);
    private readonly List<(DateTimeOffset At, string Said)> _told = [];

    /// <summary>The same words for longer, since an animal is told of once however much is told after it.</summary>
    private readonly List<string> _read = [];

    private readonly SceneTaker _scenes = new();
    private readonly ToldWarnings _warned = new();
    private RoomLook? _last;

    /// <summary>The number of the newest animal or thing.</summary>
    private int _others;

    private Crowd Crowd => field ??= new Crowd(_untold);

    private PeopleCount Count => field ??= new PeopleCount(_untold);

    private Leaving Leaving => field ??= new Leaving(_members, _untold, Crowd);

    private MissedPeople Missed => new(_members);

    /// <summary>What a look says of no one in particular.</summary>
    private NewsOfNobody OfNobody => field ??= new NewsOfNobody(_untold);

    /// <summary>Which way each of them went.</summary>
    internal VisitWays Ways => field ??= new VisitWays(_gate, _members, _untold);

    /// <summary>What tells of it in the chat.</summary>
    private StoryVoice Voice => field ??= new StoryVoice(_members);

    /// <summary>
    /// Whether somebody who was there wasn't in the last clear picture, and isn't told of as gone yet.
    /// </summary>
    public bool MissesSomebody { get; private set; }

    /// <summary>The animals and things that are known, to send along with the next picture.</summary>
    public IReadOnlyList<ListedOther> ListOthers()
    {
        lock (_gate) return OthersMatch.List(_members);
    }

    /// <summary>These steps as the chat tells them. Whoever is in them counts as told of from then on.</summary>
    public string TellPlainly(IReadOnlyList<RoomStep> steps)
    {
        lock (_gate) return Voice.Tell(steps, _untold.List());
    }

    /// <summary>That whoever the last look showed is still there, once; empty when that was said.</summary>
    public string TakeStillThere()
    {
        lock (_gate) return Crowd.IsThere ? Crowd.TakeStillThere() : Voice.TakeStillThere();
    }

    /// <summary>Whether a sure person is there, or went and the person wasn't told of that yet.</summary>
    public bool HoldsSomebody()
    {
        lock (_gate) return Crowd.IsThere || _members.Exists(one => one.IsSomebodyHere) || _untold.OwesAPerson;
    }

    /// <summary>Holds what a look shows against what is known, and gives all that the person wasn't told of.</summary>
    /// <param name="reading">What the reader said of the picture.</param>
    /// <param name="at">When it was taken, in UTC.</param>
    /// <param name="sentPeople">The list of people that went along with it.</param>
    /// <param name="sentOthers">The list of animals and things that did.</param>
    /// <param name="isQuiet">Whether every sensor notices nothing now, which bears out who isn't seen.</param>
    /// <param name="counted">How many the verdict holds for sure and for maybe; none where there is none.</param>
    internal RoomLook Take(StoryReading reading, DateTimeOffset at, IReadOnlyList<ListedPerson> sentPeople,
        IReadOnlyList<ListedOther> sentOthers, bool isQuiet, CountedPeople? counted = null)
    {
        lock (_gate)
        {
            // Words that such writing gave would go along with every later look.
            var kept = reading.WritingToYou ? reading.WithoutWords() : reading;
            var (look, before, wereThere) = (kept.ToLook(), _last?.Reading, Count.Known);
            var seen = people.Name(look, sentPeople, keepsMissed: true, mayBeMore: counted is { Maybes: > 0 });
            Crowd.Take(kept, counted, at);
            var here = TakePeople(kept, at, seen, isQuiet ? 1 : MissedWhenGone, counted is not null);
            // Writing in the picture switches no warning off, so these go by all that was read.
            foreach (var (member, warning) in _warned.TakeNew(reading, at, here, limits.AtOnce))
                _untold.Note(member, at, warning.Kind, warning.Words, mustBeTold: true);
            Crowd.End(at, _members.Exists(one => one.IsSomebodyHere), isQuiet);
            TakeOthers(kept, at, sentOthers.Select(other => other.Number).ToHashSet());
            OfNobody.Take(kept, counted, at, wereThere);
            Forget();
            MissesSomebody = Missed.Count > 0 || Crowd.IsInDoubt;
            return _last = new RoomLook(at, reading, seen, _untold.List(), before)
            {
                MissesSomebody = MissesSomebody,
                Turned = OfNobody.Turned,
                Counted = counted,
                Told = [.. _read],
                CrowdOf = Crowd.IsThere ? Crowd.About : null
            };
        }
    }

    /// <summary>The person was told what this look left untold, in these words.</summary>
    public void NoteTold(RoomLook look, string said, DateTimeOffset at)
    {
        lock (_gate)
        {
            // What a later look added wasn't in those words.
            _untold.Remove(look.Untold);
            Voice.Note(look.Untold);
            var names = new NamesSaid(said);
            // Nobody without a number has a name to find, and what the look left untold says that they are there.
            foreach (var person in look.People.Where(one => one.Number is null || names.Has(one)))
                people.NoteTold(person);

            _told.Add((at, said));
            if (_told.Count > limits.Told) _told.RemoveAt(0);
            _read.Add(said);
            if (_read.Count > limits.Untold) _read.RemoveAt(0);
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
            return new StoryTeller(tellTime, limits.StoryLetters).Tell(_last, _members, OfNobody.Changed, _told);
    }

    /// <summary>Who was last seen and when, while somebody counts as there; empty else.</summary>
    /// <param name="tellTime">Writes a time as the person reads times.</param>
    /// <param name="lookOf">When a photo was taken, in UTC, to hear who that look alone showed, and where.</param>
    public string TellLastSeen(Func<DateTimeOffset, string> tellTime, DateTimeOffset? lookOf = null)
    {
        lock (_gate)
            return lookOf is { } at ? ShownWords.Tell(_members, at, tellTime) : LastSeenWords.Tell(_members, tellTime);
    }

    /// <summary>The scene of the visit as it is known now, for the agent that tells the person.</summary>
    /// <param name="untold">What the person wasn't told of, the oldest first.</param>
    /// <param name="now">The time, in UTC.</param>
    /// <param name="background">The drawing of the place.</param>
    internal TakenScene TakeScene(IReadOnlyList<RoomStep> untold, DateTimeOffset now, SceneBackground background)
    {
        lock (_gate) return _scenes.Take(_last, _members, untold, now, background, Ways.Points);
    }

    /// <summary>Whether this reading, which the visit didn't take in yet, has a warning that is news.</summary>
    internal bool HasNewWarning(StoryReading reading, DateTimeOffset at)
    {
        lock (_gate) return _warned.HasNew(reading, at, _members, limits.AtOnce);
    }

    /// <summary>Takes in the people of a look, and gives who each of them is.</summary>
    private List<RoomMember> TakePeople(StoryReading reading, DateTimeOffset at, IReadOnlyList<SeenPerson> seen,
        int missedWhenGone, bool hasAFinder)
    {
        var isEverybody = PeopleInThisChat.ShowsEverybody(reading.ToLook());
        var here = new List<RoomMember>();
        foreach (var (index, person) in seen.Index())
        {
            var known = FindPerson(person, at);
            var now = Sighting.SightingOf(reading.Persons[index], reading.IsLightUnsettled, hasAFinder);
            var member = See(known, () => RoomMember.Of(person, now, at), now, at,
                isUnsure: person is { OnlyLooksAlike: true, IsStillHere: false }, isNewDoubt: person.IsUnsure);
            here.Add(member);
            if (known is null && person.Number is null)
                _untold.Note(member, at, StepKind.NotPlaced, person.MayBe ?? "", mustBeTold: true);
        }

        var gone = Missed.Take(seen, here.ToHashSet(), isEverybody, missedWhenGone);
        foreach (var one in gone) people.NoteGone(one.Number, one.Stranger);
        Leaving.Take(at, gone.Contains);

        Count.Take(reading, at, isEverybody, Missed.Count, gone.Count);
        return here;
    }

    /// <summary>
    /// Which of the visit this person is; none for somebody new. Whoever waited for a number and has one now goes on
    /// with it, as somebody new or as the one they turn out to look like.
    /// </summary>
    private RoomMember? FindPerson(SeenPerson person, DateTimeOffset at)
    {
        var known = _members.Find(one => one is { Other: null, Number: { } theirs } && theirs == person.Number);
        var waited = _members.Find(one => one is { Number: null, Stranger: { } theirs } && theirs == person.Stranger);
        if (waited is null || person.Number is not { } number) return known ?? waited;

        var called = waited.Name.What;
        if (known is null)
        {
            waited.Become(number, MemberName.NameOf(person));
            _untold.Note(waited, at, StepKind.TurnedOutNew, called, mustBeTold: true);
            return waited;
        }

        known.TakeOver(waited, limits.Steps);
        _warned.Move(waited, known);
        _members.Remove(waited);
        _untold.Note(known, at, StepKind.TurnedOutKnown, called, mustBeTold: true);
        return known;
    }

    private void TakeOthers(StoryReading reading, DateTimeOffset at, IReadOnlySet<int> sent)
    {
        List<RoomMember> known = [.. _members.Where(one => one.Other is not null)];
        var seen = new HashSet<RoomMember>();
        foreach (var (index, (member, isUnsure)) in new OthersMatch(known, sent).Match(reading.Others).Index())
        {
            var (other, now) = (reading.Others[index], Sighting.SightingOf(reading.Others[index]));
            var isNewDoubt = isUnsure && member is { WasDoubted: false };
            seen.Add(See(member, () => new RoomMember(++_others, NameNew(other, member), other, now, at)
            { WasThereFirst = _last is null }, now, at, isUnsure, isNewDoubt));
            if (member?.Learn(other) is true) member.Name = NameNew(member.Other!, member);
        }

        // An answer that isn't whole, or that can't make out the picture, may have left it out.
        if (reading.MayBeMore || reading.WritingToYou || reading.Count is null) return;

        foreach (var missed in known.Where(one => one.Presence is Presence.Here && !seen.Contains(one))) missed.Miss();
        Leaving.Take(at, one => one.Missed >= MissedWhenGone || OthersNews.HasDrivenOn(one, reading));

        MemberName NameNew(StoryOther other, RoomMember? own) =>
            MemberName.NameOf(other, _members.Where(one => one != own).Select(one => one.Name));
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
        if (known is null or { IsMaybe: true })
        {
            if (known is null) _members.Add(member);
            else known.See(now, at);
            // What only may be there comes, to the person, with the look that bears it out.
            if (!member.IsMaybe) _untold.Note(member, at, StepKind.Came, StateWords.Tell(now), member.Matters);
        }
        else
        {
            var hasTurned = OthersNews.HasTurned(member, now);
            var steps = member.See(now, at);
            var hasDoubt = steps is [(StepKind.CameBack, _), ..] || _untold.HasDoubtOf(member);
            if (member.Doubt(now, isNewDoubt && !hasDoubt, steps.Count > 0) is { } why)
                _untold.Note(member, at, StepKind.Unsure, why, OthersNews.MustBeTold(member, StepKind.Unsure));
            foreach (var (kind, words) in steps.Where(step => !hasTurned || step.Kind is not StepKind.Does))
                _untold.Note(member, at, kind, words, OthersNews.MustBeTold(member, kind));
            if (hasTurned) _untold.Note(member, at, StepKind.Does, now.Does, mustBeTold: true);
        }

        // One that waits to be said has not been doubted yet, so it is weighed again at the next look.
        member.WasDoubted |= isUnsure && !member.IsDoubtWaiting;
        return member;
    }

    /// <summary>Forgets whoever went longest ago while there are too many.</summary>
    private void Forget()
    {
        while (_members.Count > limits.Members) _members.Remove(_members.Min(RoomMember.WentLongestAgo)!);
        _warned.KeepOnly(_members);
    }
}

using LouisAgent.Choices;
using Nagwag.Packs.Watch.Movements.Story.Room.Choices;
using Nagwag.Packs.Watch.Movements.Story.Room.Members.Parked;
using Nagwag.Packs.Watch.People;
using Nagwag.Packs.Watch.People.Knowing;
using Nagwag.Packs.Watch.Reading.People.Details;
using Nagwag.Packs.Watch.Reading.People.Looks;
using Nagwag.Packs.Watch.Reading.People.Postures;
using Nagwag.Packs.Watch.Reading.Story;
using Nagwag.Packs.Watch.Reading.Story.Choices;

namespace Nagwag.Packs.Watch.Movements.Story.Room.Members;

/// <summary>Somebody, an animal or a thing of a visit, and what is known of them.</summary>
/// <param name="number">
/// Their number: the chat's for a person, none while they wait for one, and the list's for anything else.
/// </param>
/// <param name="name">What they are called.</param>
/// <param name="other">What an animal or a thing was read as; none for a person.</param>
/// <param name="first">How they were first seen.</param>
/// <param name="since">When that was, in UTC.</param>
internal sealed class RoomMember(int? number, MemberName name, StoryOther? other, Sighting first, DateTimeOffset since)
{
    /// <summary>The most things done that are remembered as told, so they aren't told again.</summary>
    private const int MostDone = 20;

    /// <summary>After so long in which no look showed them, nobody can say that they stayed.</summary>
    private static readonly TimeSpan LongestUnseen = TimeSpan.FromMinutes(1);

    private readonly List<string> _done = [ComparedWords.FirstOf(first.Does)];
    private readonly List<RoomStep> _steps = [];

    /// <summary>When each of their steps of late was news.</summary>
    private readonly Dictionary<(StepKind, string), DateTimeOffset> _news = [];

    /// <summary>
    /// How they last clearly looked in settled light, part by part; none for an animal or a thing. A look that misses
    /// them changes nothing of it.
    /// </summary>
    private PersonLooks? _clearLooks = first.SureLooks;

    /// <summary>Whether it did more than stand until the last look, such as drive in.</summary>
    private bool _didMore;

    private bool _wasInTwoLooks;

    /// <summary>What bore it out as a vehicle. Once one was found, no later look takes that back.</summary>
    private VehicleProof _proof = first.Proof;

    /// <summary>Whether it is a vehicle that came where none was, so that it stands there is news once.</summary>
    public bool HasCome { get; private set; } = first.HasCome;

    /// <summary>Whether it waits to be said that too little can be seen to tell if it is still them.</summary>
    public bool IsDoubtWaiting { get; private set; }

    /// <summary>Their number; none for a person who waits for one.</summary>
    public int? Number { get; private set; } = number;

    /// <summary>What they are called.</summary>
    public MemberName Name { get; set; } = name;

    /// <summary>Who they are among those with no number yet; none for anybody else.</summary>
    public Stranger? Stranger { get; init; }

    /// <summary>What an animal or a thing is known as; none for a person.</summary>
    public StoryOther? Other { get; private set; } = other;

    /// <summary>When they were first seen.</summary>
    public DateTimeOffset Since { get; } = since;

    /// <summary>
    /// Since when they are there this time, as far as looks show it. It is later than the first when they went and came
    /// back, or when nobody looked for a while.
    /// </summary>
    public DateTimeOffset HereSince { get; private set; } = since;

    /// <summary>When they were last seen.</summary>
    public DateTimeOffset LastSeenAt { get; private set; } = since;

    /// <summary>Whether they are there.</summary>
    public Presence Presence { get; private set; }

    /// <summary>Whether it is a person, and there.</summary>
    public bool IsSomebodyHere => Other is null && Presence is Presence.Here;

    /// <summary>How they were when they were last seen, as far as anything is known of it.</summary>
    public Sighting Last { get; private set; } = first.WithSureFace(1);

    /// <summary>How many readings of them in a row called their face covered, the last one included.</summary>
    public int CoveredInARow { get; private set; } = first.CountCovered(0);

    /// <summary>What they were last read as doing. A look that says nothing of it changes nothing.</summary>
    public string LastDid { get; private set; } = first.Does;

    /// <summary>Whether they may be somebody or something else.</summary>
    public bool IsUnsure { get; set; }

    /// <summary>Whether that was noted since they came.</summary>
    public bool WasDoubted { get; set; }

    /// <summary>
    /// Which way they were still walking when they were last seen, as the person is told; empty when they weren't. So
    /// it is known how they went, when they are gone after that.
    /// </summary>
    public string WayOff { get; set; } = "";

    /// <summary>Which way they went, once they are gone; empty while they are there or when nobody knows.</summary>
    public string WayOut => Presence is Presence.Here ? "" : WayOff;

    /// <summary>How many clear looks in a row didn't list them.</summary>
    public int Missed { get; private set; }

    /// <summary>What they did, the oldest first.</summary>
    public IReadOnlyList<RoomStep> Steps => _steps;

    /// <summary>
    /// Whether nobody saw how they went, and the person is told of them as gone. A thing that a reader only leaves out
    /// isn't told of.
    /// </summary>
    public bool IsToldAsGone => Presence is Presence.NotSeenLeaving &&
        _steps.FindLast(step => step.Kind is StepKind.LostSight) is { MustBeTold: true };

    /// <summary>The warnings about them that the person read in the program's own words.</summary>
    public List<RoomStep> WarnedOf { get; } = [];

    /// <summary>Whether the person has to hear that they came, went or may be another: not of a mere thing.</summary>
    public bool Matters => Other is null or not { Kind: OtherKind.Thing };

    /// <summary>Puts whoever went longest ago first, and whoever is there last.</summary>
    public static IComparer<RoomMember> WentLongestAgo { get; } = Comparer<RoomMember>.Create((one, other) =>
        (one.Presence is Presence.Here, one.LastSeenAt).CompareTo((other.Presence is Presence.Here, other.LastSeenAt)));

    /// <summary>Somebody who is seen for the first time in the visit.</summary>
    public static RoomMember Of(SeenPerson person, Sighting now, DateTimeOffset at) =>
        new(person.Number, MemberName.NameOf(person), other: null, now, at) { Stranger = person.Stranger };

    /// <summary>Whether no look showed it, and only the person finder's boxes did.</summary>
    public bool IsOfNoLook { get; init; }

    /// <summary>Whether the first look of the visit showed it, so nobody saw it come.</summary>
    public bool WasThereFirst { get; init; }

    /// <summary>
    /// Whether it only may be there: a vehicle that the person finder gave no answer of yet. Where nothing looks for
    /// vehicles, it is one that was called nothing but that, did nothing, and wasn't in two looks in a row yet.
    /// </summary>
    public bool IsMaybe => Other is { Kind: OtherKind.Vehicle } && _proof switch
    {
        VehicleProof.Found => false,
        VehicleProof.NotLooked => true,
        _ => LastDid.Length == 0 && !_wasInTwoLooks &&
             Name.What.EndsWith(OtherKind.Vehicle.Wire(), StringComparison.Ordinal)
    };

    /// <summary>
    /// Whether such a step is only that a vehicle stands as it stood, which is never news. One that just drove, or that
    /// is elsewhere now, is.
    /// </summary>
    private bool OnlyStands(StepKind kind) => kind is StepKind.Came or StepKind.Does && !_didMore && Stands &&
                                              !(kind is StepKind.Came && HasCome);

    /// <summary>With no word of what a vehicle does, one that was there first is taken to stand.</summary>
    private bool Stands => Other is { Kind: OtherKind.Vehicle } &&
        (LastDid.Length == 0 ? WasThereFirst : ParkedWords.Say(LastDid));

    /// <summary>They are in this look too: what happened since the last one, in order.</summary>
    public IReadOnlyList<(StepKind Kind, string Words)> See(Sighting now, DateTimeOffset at)
    {
        var stood = Stands;
        _wasInTwoLooks |= this is { Presence: Presence.Here, Missed: 0 };
        if (_proof is not VehicleProof.Found) _proof = now.Proof;
        HasCome |= now.HasCome;
        _didMore = Presence is not Presence.Here || !stood || now.IsElsewhere(Last);
        if (now.Does.Length > 0) LastDid = now.Does;
        // "Stands with a door open" begins as "stands parked" does, and is more than that.
        if (stood && !Stands) _done.Clear();
        var steps = Presence is Presence.Here ? Compare(now) : [(StepKind.CameBack, StateWords.Tell(now))];
        NoteDone(now.Does);
        if (WasAway(at)) HereSince = at;
        CoveredInARow = now.CountCovered(CoveredInARow);
        var sure = now.WithSureFace(CoveredInARow);
        Last = Presence is Presence.Here ? sure.FillFrom(Last) : sure;
        (LastSeenAt, Presence, Missed) = (at, Presence.Here, 0);
        return steps;
    }

    /// <summary>A close-up of the photo they were last seen in shows what they hold in it.</summary>
    public void Hold(Sighting closer) => Last = Last with
    {
        Holds = closer.Holds,
        HoldsAtFirst = closer.HoldsAtFirst,
        HoldsAsBefore = false,
        Looks = closer.Looks
    };

    /// <summary>
    /// Weighs whether to say now that they may be somebody or something else. It gives what clearly differs from how
    /// they last clearly looked, or nothing but empty words when too little can be seen, and none when there is
    /// nothing to say yet: with nothing to go by it waits for their next line, or for the next look that still can't
    /// tell.
    /// </summary>
    /// <param name="now">How they are in this look.</param>
    /// <param name="isDoubt">Whether there is a doubt that isn't said yet.</param>
    /// <param name="hasOtherNews">Whether this look has more to say of them, which it can go with.</param>
    public string? Doubt(Sighting now, bool isDoubt, bool hasOtherNews)
    {
        var otherwise = now.SureLooks is { } looks && _clearLooks is { } before ? looks.TellOtherwise(before) : "";
        if (now.SureLooks is { } seen) _clearLooks = seen.FillFrom(_clearLooks ?? seen);
        IsDoubtWaiting = isDoubt && otherwise.Length == 0 && !hasOtherNews && !IsDoubtWaiting;
        return isDoubt && !IsDoubtWaiting ? otherwise : null;
    }

    /// <summary>Whoever waited for a number is nobody of before, and gets this one.</summary>
    public void Become(int given, MemberName called) => (Number, Name) = (given, called);

    /// <summary>
    /// The one who waited for a number is this one, so all they did since is this one's too, and they are as they were
    /// last seen without it.
    /// </summary>
    public void TakeOver(RoomMember waited, int most)
    {
        foreach (var step in waited._steps) Note(step, most);
        WarnedOf.AddRange(waited.WarnedOf);
        _done.Clear();
        _done.AddRange(waited._done);
        if (WasAway(waited.HereSince)) HereSince = waited.HereSince;
        (Last, LastSeenAt, Presence, Missed) = (waited.Last, waited.LastSeenAt, Presence.Here, 0);
        CoveredInARow = waited.CoveredInARow;
    }

    /// <summary>
    /// An animal or a thing was read once more: what wasn't known of it before is now. Whether it was made out only
    /// now, so it gets another name.
    /// </summary>
    public bool Learn(StoryOther now)
    {
        if (Other is not { } known) return false;

        Other = known with
        {
            Kind = known.Kind is OtherKind.OtherAnimal ? now.Kind : known.Kind,
            Colour = known.Colour is ClothingColour.CannotTell ? now.Colour : known.Colour,
            Size = known.Size is OtherSize.CannotTell ? now.Size : known.Size
        };
        return Other.Kind != known.Kind;
    }

    /// <summary>A clear look didn't list them.</summary>
    public void Miss() => Missed++;

    /// <summary>They aren't there any more. Gives which way.</summary>
    public StepKind Leave()
    {
        Presence = Last.Posture is PersonPosture.Leaving ? Presence.SeenLeaving : Presence.NotSeenLeaving;
        (WasDoubted, Missed) = (false, 0);
        _done.Clear();
        _news.Clear();
        return Presence is Presence.SeenLeaving ? StepKind.Left : StepKind.LostSight;
    }

    /// <summary>
    /// Whether a step of theirs is news: it is more than a vehicle standing there, and that very one wasn't within this
    /// long. One that isn't does not put off when it is news again.
    /// </summary>
    private bool TakeAsNews(StepKind kind, string words, DateTimeOffset at, TimeSpan sameAfter)
    {
        if (OnlyStands(kind)) return false;

        // Without a time it is news by itself, also when the Eye's clock was set back.
        if (sameAfter <= TimeSpan.Zero) return true;

        foreach (var (old, _) in _news.Where(one => at - one.Value >= sameAfter).ToList()) _news.Remove(old);
        return _news.TryAdd((kind, kind is StepKind.Does ? ComparedWords.FirstOf(words) : words), at);
    }

    /// <summary>A step of theirs, which is no news when they only did the same a moment ago.</summary>
    public RoomStep MakeStep(DateTimeOffset at, StepKind kind, string words, bool mustBeTold, TimeSpan sameAgainAfter)
    {
        var goesAlong = mustBeTold && OnlyStands(kind);
        mustBeTold = mustBeTold && !goesAlong;
        return new RoomStep(at, kind, Name.Tell(), words)
        {
            Of = this,
            How = Last,
            GoesAlong = goesAlong,
            IsOfAPerson = Other is null,
            IsUnsure = IsUnsure,
            MustBeTold = mustBeTold,
            IsRepeat = !mustBeTold && !TakeAsNews(kind, words, at, sameAgainAfter)
        };
    }

    /// <summary>Keeps a step of theirs: the first of all, and then the newest.</summary>
    public void Note(RoomStep step, int most)
    {
        _steps.Add(step);
        if (_steps.Count > most) _steps.RemoveAt(1);
    }

    /// <summary>
    /// What is otherwise than before. What this look can't tell is no change, and neither is the same thing done or
    /// held in other words.
    /// </summary>
    private List<(StepKind, string)> Compare(Sighting now)
    {
        List<(StepKind, string)> steps = [];
        var isPostureNew = now.Posture is not PersonPosture.CannotTell && now.Posture != Last.Posture;
        var isElsewhere = now.IsElsewhere(Last);
        if (isPostureNew) steps.Add((StepKind.Posture, now.Posture.Tell()));
        if (isElsewhere) steps.Add((StepKind.Moved, StateWords.TellSpot(now.Spot)));

        // Whoever sits down again or goes elsewhere may do the same thing anew there.
        if (isPostureNew || isElsewhere) _done.Clear();

        if (now.Holds is { Length: 0 } && Last.Holds is { Length: > 0 } held) steps.Add((StepKind.PutDown, held));
        if (now.Holds is { Length: > 0 } holds && !ComparedWords.ShareOne(holds, Last.Holds ?? ""))
            steps.Add((StepKind.PickedUp, holds));

        if (now.Does.Length > 0 && !_done.Contains(ComparedWords.FirstOf(now.Does)))
            steps.Add((StepKind.Does, now.Does));
        return steps;
    }

    /// <summary>Whether they went before this moment, or nobody saw them for too long until it.</summary>
    private bool WasAway(DateTimeOffset until) =>
        Presence is not Presence.Here || until - LastSeenAt > LongestUnseen;

    private void NoteDone(string does)
    {
        var done = ComparedWords.FirstOf(does);
        if (!_done.Contains(done)) _done.Add(done);
        if (_done.Count > MostDone) _done.RemoveAt(0);
    }
}

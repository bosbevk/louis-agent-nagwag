using LouisAgent.Abstractions.Messages;
using Nagwag.Packs.Watch.Messages.Room;
using Nagwag.Packs.Watch.Photos;
using Nagwag.Packs.Watch.Spotting.Maybe;
using Nagwag.Packs.Watch.Spotting.Verdicts;

namespace Nagwag.Packs.Watch.Movements.Story.Room.Maybe;

/// <summary>
/// Those of a visit who may be there: only the person finder saw them, or only the model. None of them has a number or
/// counts as there, and what the person has to read of them waits here until somebody tells it.
/// </summary>
/// <param name="limits">How long each is looked at, and how often it is told.</param>
/// <param name="clock">The steady time.</param>
internal sealed class MaybePeople(MaybeLimits limits, TimeProvider clock)
{
    /// <summary>The turn of whoever has none before the others.</summary>
    public const int NoTurn = int.MaxValue;

    /// <summary>How many times close-ups were cut.</summary>
    private int _closeUps;

    /// <summary>Held for each look at them and each change, since a burst weighs answers beside the looks.</summary>
    private readonly Lock _gate = new();

    private readonly List<MaybePerson> _all = [];

    /// <summary>What waits to be read of those who are gone.</summary>
    private readonly List<(MaybePerson One, string Words)> _gone = [];

    /// <summary>The most people a look was sure of since the person last read that all are gone.</summary>
    private int _mostSure;

    /// <summary>When the photo was taken that they last read that of, and how many had gone; neither before.</summary>
    private (DateTimeOffset? At, int People) _allGone;

    /// <summary>When the newest photo was taken that showed one of them gone; none when that isn't known.</summary>
    private DateTimeOffset? _goneAt;

    /// <summary>The line about one who turned out to be a person; none when there is none.</summary>
    private MaybeLine? _sure;

    /// <summary>Whether anybody may be there who isn't muted.</summary>
    public bool HasOpen
    {
        get
        {
            lock (_gate) return _all.Exists(one => !one.IsSettled);
        }
    }

    /// <summary>Whether anybody may be there at all.</summary>
    public bool IsAny
    {
        get
        {
            lock (_gate) return _all.Count > 0;
        }
    }

    /// <summary>Whether the person has something to read that may wait.</summary>
    public bool HasWaiting
    {
        get
        {
            lock (_gate) return _gone.Count > 0 || _all.Exists(IsOwed);
        }
    }

    /// <summary>Whether whoever the finder has here is a muted one that isn't due for a check.</summary>
    public bool IsMuted(FoundPerson found)
    {
        lock (_gate) return _all.Exists(one => one.IsSettled && !one.IsDueForACheck && one.IsAt(found));
    }

    /// <summary>
    /// When whoever is here gets a close-up, the lowest first: whoever had one the longest ago of those who may be
    /// there and aren't muted. Everybody else comes after them.
    /// </summary>
    public int FindTurn(FoundPerson found)
    {
        lock (_gate) return _all.Find(one => !one.IsSettled && one.IsAt(found))?.LastCloseUp ?? NoTurn;
    }

    /// <summary>These had a close-up, so others have their turn next.</summary>
    public void NoteCloseUps(IReadOnlyList<FoundPerson> found)
    {
        lock (_gate)
        {
            _closeUps++;
            foreach (var one in _all.Where(one => found.Any(one.IsAt))) one.LastCloseUp = _closeUps;
        }
    }

    /// <summary>
    /// Takes in what one answer came to. Whoever may be in it is kept, and whoever it shows to be a person, or gone, is
    /// a maybe no more.
    /// </summary>
    public void Take(WeighedLook look)
    {
        if (look.Verdict is not { } verdict) return;

        lock (_gate)
        {
            if (look.IsInTheStory) _mostSure = Math.Max(_mostSure, look.Sure);
            var (sure, doubtful) = Split(look);
            var before = _all.ToList();
            var seen = new HashSet<MaybePerson>();
            foreach (var found in doubtful) seen.Add(See(look, found, before.Except(seen)));
            // Somebody only the model sees has no place, so any who isn't muted may be them.
            if (HasOneWithoutAPlace(look, verdict)) seen.Add(See(look, null, before.Except(seen)));

            foreach (var one in before.Except(seen))
            {
                if (sure.Any(one.IsAt) || one.IsAmong(look)) EndAsAPerson(one, look);
                else if (!look.Found.Concat(look.Faint).Any(one.IsAt) && one.Miss(look)) EndAsGone(one, look);
            }
        }
    }

    /// <summary>
    /// Somebody counted this many people in the photo of a look that was taken in already. Whoever is beyond its sure
    /// ones may be there.
    /// </summary>
    public void NoteMore(WeighedLook look, int counted)
    {
        if (look is not { Verdict: PersonVerdict.Person } || counted <= Math.Max(look.Sure, look.Found.Count)) return;

        lock (_gate)
        {
            var one = _all.Find(one => one.HasNoPlace && ReferenceEquals(one.Photo, look.Photo)) ??
                      See(look, null, _all);
            one.NoteCounted(counted);
        }
    }

    /// <summary>Whether somebody turned out to be a person, which never waits.</summary>
    public bool HasSure
    {
        get
        {
            lock (_gate) return _sure is not null;
        }
    }

    /// <summary>The line that somebody turned out to be a person, once; none when nobody did.</summary>
    public MaybeLine? TakeSure()
    {
        lock (_gate)
        {
            var line = _sure;
            _sure = null;
            return line;
        }
    }

    /// <summary>
    /// All that waits in one line, once: who is gone, and who may be in the newest photo. One of an older photo waits
    /// on, since a line is about one photo alone.
    /// </summary>
    public MaybeLine? TakeWaiting()
    {
        lock (_gate)
        {
            var photo = _all.FindLast(IsOwed)?.Photo;
            var owed = _all.Where(one => IsOwed(one) && ReferenceEquals(one.Photo, photo)).ToList();
            string[] said = [.. _gone.Select(one => one.Words).Distinct(), .. owed.Select(TellOpen).Distinct()];
            if (said.Length == 0) return null;

            _gone.Clear();
            owed.ForEach(one => one.NoteTold());
            return new MaybeLine(string.Join(' ', said), photo) { GoneAt = _goneAt };
        }
    }

    /// <summary>
    /// The person read what a look showed. Once all who were there are gone, whoever may have been one of them in that
    /// photo or an older one is no news any more, and one beyond as many as they were still is.
    /// </summary>
    /// <param name="people">How many people that look had.</param>
    /// <param name="allGoneAt">When its photo was taken, if they read that all are gone; none else.</param>
    public void NoteRead(int people, DateTimeOffset? allGoneAt)
    {
        lock (_gate)
        {
            // A look that was slower than a newer set was never taken in here, though the person reads of it.
            _mostSure = Math.Max(_mostSure, people);
            // Two lines may tell it of one photo, and the first has the count.
            if (allGoneAt is null || _allGone.At == allGoneAt) return;

            (_allGone, _mostSure) = ((allGoneAt, _mostSure), 0);
            _gone.RemoveAll(gone => WentWithAll(gone.One));
        }
    }

    /// <summary>The person read the same words another way, so they needn't read them here.</summary>
    public void NoteTold()
    {
        lock (_gate) _all.ForEach(one => one.NoteTold());
    }

    /// <summary>The person read of whoever may be in this photo in other words.</summary>
    public void NoteTold(EyePhoto photo)
    {
        lock (_gate) _all.FindAll(one => ReferenceEquals(one.Photo, photo)).ForEach(one => one.NoteTold());
    }

    /// <summary>So many people are there that nobody is told of each of them, so nobody is followed here.</summary>
    public void Forget()
    {
        lock (_gate)
        {
            _sure = null;
            _gone.Clear();
            _all.Clear();
        }
    }

    /// <summary>The person asked for quiet, so nothing of until now is told any more.</summary>
    public void Hush()
    {
        lock (_gate)
        {
            _sure = null;
            _gone.Clear();
            _all.ForEach(one => one.Hush());
        }
    }

    /// <summary>What a model reads of them in the story of the visit; empty when there are none.</summary>
    public string TellStory()
    {
        lock (_gate) return string.Join('\n', _all.Select(TellInStory).Distinct());
    }

    /// <summary>
    /// Whom the finder has that both are sure of, and whom only one of them sees. With more than the model counts, a
    /// muted one is doubted first, and then whoever it is the least sure of.
    /// </summary>
    private (IReadOnlyList<FoundPerson> Sure, IReadOnlyList<FoundPerson> Doubtful) Split(WeighedLook look)
    {
        if (look.Verdict is PersonVerdict.Maybe) return ([], look.Found);
        if (look.Verdict is not PersonVerdict.Person) return ([], []);

        var ranked = look.Found.Where(one => !one.MayBeAnimal)
            .OrderBy(found => _all.Exists(one => one.IsSettled && one.IsAt(found)))
            .ThenByDescending(found => found.Score).ToList();
        return ([.. ranked.Take(look.Sure)], [.. ranked.Skip(look.Sure)]);
    }

    /// <summary>Whether the model sees somebody the finder has no place for.</summary>
    private static bool HasOneWithoutAPlace(WeighedLook look, PersonVerdict verdict) => verdict switch
    {
        PersonVerdict.Maybe => look.Found.Count == 0,
        PersonVerdict.Person => look.HasLooked && look.Counted > look.Sure,
        _ => false
    };

    /// <summary>Whoever this is of those known, or somebody new, and that they may be in this look.</summary>
    private MaybePerson See(WeighedLook look, FoundPerson? found, IEnumerable<MaybePerson> known)
    {
        var open = known.OrderBy(one => one.HasNoPlace).ToList();
        var one = found is null
            ? open.FindLast(one => !one.IsSettled && !look.Found.Any(one.IsAt))
            : open.Find(one => one.IsAt(found)) ?? open.Find(one => one.HasNoPlace);
        if (one is null) _all.Add(one = new MaybePerson(limits, clock, look.Sure));

        one.See(look, found);
        return one;
    }

    private void EndAsAPerson(MaybePerson one, WeighedLook look)
    {
        _all.Remove(one);
        // The visit's story tells of whoever a look is sure of, but nobody tells of a burst's.
        if (one.WasTold) _sure = new MaybeLine(MessageText.Format(RoomMessage.IsAPerson), look.Photo);
        else if (!look.IsInTheStory)
            _sure = new MaybeLine(one.Tell(RoomMessage.SeesAPerson, RoomMessage.SeesSomebodyElse), look.Photo);
    }

    private void EndAsGone(MaybePerson one, WeighedLook look)
    {
        _all.Remove(one);
        // Those it was counted with are told of as gone too, and that says it of all of them.
        if ((one is { WasTold: true, IsOneMoreOfSome: true } && look.SeesNobody) || WentWithAll(one)) return;

        _goneAt = look.Photo.TakenAt;
        _gone.Add((one, one.WasTold
            ? MessageText.Format(RoomMessage.MaybeGone)
            : one.Tell(RoomMessage.MaybeWasThere, RoomMessage.MaybeElseWasThere)));
    }

    private bool WentWithAll(MaybePerson one) => one.WentWith(_allGone.At, _allGone.People);

    private bool IsOwed(MaybePerson one) => one.IsOwed && !WentWithAll(one);

    private static string TellOpen(MaybePerson one) =>
        one.TellHowMany() ?? one.Tell(RoomMessage.MaybeAPerson, RoomMessage.MaybeSomebodyElse);

    private static string TellInStory(MaybePerson one) =>
        one.Tell(RoomMessage.MaybeInStory, RoomMessage.MaybeElseInStory);
}

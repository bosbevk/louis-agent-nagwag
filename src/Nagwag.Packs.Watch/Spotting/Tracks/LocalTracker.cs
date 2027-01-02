using Nagwag.Packs.Watch.Spotting.Answers;
using Nagwag.Packs.Watch.Spotting.Boxes;
using Nagwag.Packs.Watch.Spotting.Tracks.Looks;

namespace Nagwag.Packs.Watch.Spotting.Tracks;

/// <summary>
/// Keeps one number for each person or animal between the stills of a visit, by where their boxes are and when,
/// knowing no face. It takes one caller at a time; two at once would spoil its tracks.
/// <para>
/// Don't conclude from it that the same number is the same person, that no doubt means nobody was swapped, that certain
/// means everybody in the photo is known, that out of sight or an empty list means gone, or anything of what somebody
/// does. Read the whole photo at any new number and any number out of sight, and never go longer than a set time
/// without reading it.
/// </para>
/// </summary>
/// <param name="limits">When two boxes are one, and how long a track is held.</param>
/// <param name="clock">The steady clock the stills' times come from.</param>
public sealed class LocalTracker(TrackLimits limits, TimeProvider clock)
{
    private readonly List<HeldTrack> _held = [];
    private readonly CloseLooks _closeLooks = new(limits, clock);
    private long _lastId;
    private long? _lastTakenAt;

    /// <summary>
    /// Takes the spotter's answer for one still, with the clock's steady time when that still was taken. A failed look
    /// changes nothing, and neither does a still no later than one already followed.
    /// </summary>
    public TrackedStill Follow(SpotterAnswer answer, long takenAt) => answer switch
    {
        NotSpotted failed => LeaveAsItIs(takenAt, failed.Why, callsForALook: false),
        Spotted spotted when takenAt <= _lastTakenAt => LeaveAsItIs(takenAt, null, spotted.CallsForALook),
        Spotted spotted => FollowBoxes(spotted, takenAt),
        _ => throw new ArgumentOutOfRangeException(nameof(answer))
    };

    /// <summary>
    /// Forgets every track and every look, for a new visit or a camera that was turned. No number is used again, and a
    /// still taken before now is refused.
    /// </summary>
    public void Clear()
    {
        _held.Clear();
        _closeLooks.Forget();

        // A still of the visit before may be later than the last one followed, so the latest time moves to now.
        _lastTakenAt = Math.Max(clock.GetTimestamp(), _lastTakenAt ?? long.MinValue);
    }

    /// <summary>Matches the boxes, ends what was unseen too long, and starts a track for each box left over.</summary>
    private TrackedStill FollowBoxes(Spotted spotted, long takenAt)
    {
        _lastTakenAt = takenAt;
        var longUnseen = End(track => clock.GetElapsedTime(track.SeenAt, takenAt) > limits.LongestUnseen);

        var match = new StillMatch(_held, spotted.Boxes, takenAt, limits, clock);
        var trackOfBox = new HeldTrack?[spotted.Boxes.Count];
        foreach (var pair in match.Pairs)
        {
            trackOfBox[pair.Box] = pair.Track;
            var unseen = clock.GetElapsedTime(pair.Track.SeenAt, takenAt);
            pair.Track.SeeAgain(spotted.Boxes[pair.Box].Area, takenAt, unseen, limits);
        }

        // Only a look that would have shown them says anything of those not found. A track found just now is no such.
        var missed = End(track =>
            clock.GetElapsedTime(track.SeenAt, takenAt) > limits.EndsAfter && spotted.WouldShow(track.Area));
        foreach (var track in _held.Where(track => track.SeenAt != takenAt && spotted.WouldShow(track.Area)))
            track.Miss();
        IReadOnlyList<long> ended = [.. longUnseen, .. missed];

        var isEveryBoxHeld = StartTracks(spotted.Boxes, trackOfBox, takenAt);
        match.DoubtCloseOnes(trackOfBox, takenAt);

        _closeLooks.Note(spotted.Looked, takenAt);
        var isAllTold = isEveryBoxHeld && !spotted.CallsForALook;
        var coveredWithin = isAllTold ? _closeLooks.CountCoveredWithin(spotted.Looked, takenAt) : null;

        var tracks = _held.Select(track =>
            track.Tell(track.SeenAt == takenAt, clock.GetElapsedTime(track.SeenAt, takenAt)));
        return new TrackedStill([.. tracks], ended, coveredWithin, spotted.CallsForALook, spotted.Care, spotted.Looked,
            Failed: null, IsOutOfTurn: false);
    }

    /// <summary>Lets go of the tracks this holds for, and says which they were.</summary>
    private List<long> End(Func<HeldTrack, bool> isOver)
    {
        var ended = _held.Where(isOver).ToList();
        _held.RemoveAll(ended.Contains);
        return [.. ended.Select(track => track.Id)];
    }

    /// <summary>
    /// Starts a track for each box that has none while there is room, people before animals. It says whether every
    /// box got one.
    /// </summary>
    private bool StartTracks(IReadOnlyList<SpottedBox> boxes, HeldTrack?[] trackOfBox, long takenAt)
    {
        var newcomers = Enumerable.Range(0, boxes.Count)
            .Where(box => trackOfBox[box] is null)
            .OrderByDescending(box => boxes[box].Kind == SpottedKind.Person)
            .ThenByDescending(box => boxes[box].Score)
            .ToList();
        foreach (var box in newcomers)
        {
            if (_held.Count >= limits.MostTracks)
                return false;

            var track = new HeldTrack(++_lastId, boxes[box], takenAt);
            _held.Add(track);
            trackOfBox[box] = track;
        }

        return true;
    }

    /// <summary>
    /// What is told of a still nothing is made of: every track as it was, none of them seen, and only the time gone on.
    /// </summary>
    private TrackedStill LeaveAsItIs(long takenAt, SpotterFailure? failed, bool callsForALook)
    {
        // A busy spotter's refusal of a later still may come before an earlier still's answer, so it is no last time.
        var now = Math.Max(takenAt, _lastTakenAt ?? takenAt);
        var tracks = _held.Select(track => track.Tell(false, clock.GetElapsedTime(track.SeenAt, now)));
        return new TrackedStill([.. tracks], [], WholeViewCoveredWithin: null, callsForALook, Care: null, Looked: [],
            failed, IsOutOfTurn: failed is null);
    }
}

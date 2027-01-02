using LouisAgent.Abstractions.Messages;
using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Packs.Watch.Marks.Checking;
using Nagwag.Packs.Watch.Messages.Room;
using Nagwag.Packs.Watch.Messages.Room.Holes;
using Nagwag.Packs.Watch.Movements.Story.Room.Members;
using Nagwag.Packs.Watch.Movements.Story.Room.Telling;
using Nagwag.Packs.Watch.Photos;
using Nagwag.Packs.Watch.Spotting.Maybe;
using Nagwag.Packs.Watch.Spotting.Verdicts;

namespace Nagwag.Packs.Watch.Movements.Story.Room.Maybe;

/// <summary>Somebody who may be there, from when only one of the two saw them until it is certain.</summary>
/// <param name="limits">How long they are looked at before they are muted.</param>
/// <param name="clock">The steady time.</param>
/// <param name="beside">How many sure people were there beside them.</param>
internal sealed class MaybePerson(MaybeLimits limits, TimeProvider clock, int beside)
{
    /// <summary>How many answers in a row have to see nobody before they are gone.</summary>
    private const int NobodyWhenGone = 2;

    private long? _track;
    private ViewArea? _area;

    /// <summary>Where they stood when they last began to stand still, and since when that is.</summary>
    private ViewArea? _stood;
    private long _stillSince;
    private int _stillAnswers;

    /// <summary>The most people anybody counted with them.</summary>
    private int _most;

    /// <summary>The most people the finder had in a photo they may be in.</summary>
    private int _mostFound;

    private int _nobodyAnswers;
    private long _checkedAt;
    private long? _toldAt;

    /// <summary>Whether they never moved, and the person hears no more of them for a while.</summary>
    public bool IsSettled { get; private set; }

    /// <summary>Whether the person has yet to read that they may be there.</summary>
    public bool IsOwed { get; private set; } = true;

    /// <summary>The newest photo they may be in.</summary>
    public EyePhoto? Photo { get; private set; }

    /// <summary>Which round of close-ups last had one of them; 0 for none.</summary>
    public int LastCloseUp { get; set; }

    /// <summary>Whether the finder never had a place for them.</summary>
    public bool HasNoPlace => _area is null;

    /// <summary>Whether they are only a higher count of people of whom others are sure.</summary>
    public bool IsOneMoreOfSome => HasNoPlace && beside > 0;

    /// <summary>Whether the person read of them.</summary>
    public bool WasTold => _toldAt is not null;

    /// <summary>Whether a muted one is due for a few photos again.</summary>
    public bool IsDueForACheck => clock.GetElapsedTime(_checkedAt) >= limits.RecheckEvery;

    /// <summary>Whether this is where they are, or the finder follows them there.</summary>
    public bool IsAt(FoundPerson found) =>
        (found.Track is { } track && track == _track) || (_area is { } area && Overlap.AreAlike(area, found.Area));

    /// <summary>Whether a look shows that they are a person: it is sure of more than were there beside them.</summary>
    public bool IsAmong(WeighedLook look) => HasNoPlace && look is { HasLooked: true } && look.Sure > beside;

    /// <summary>They may be in this look too.</summary>
    /// <param name="look">The look.</param>
    /// <param name="found">Where the finder has them; none when only the model sees somebody.</param>
    public void See(WeighedLook look, FoundPerson? found)
    {
        var now = clock.GetTimestamp();
        (Photo, _nobodyAnswers, _checkedAt) = (look.Photo, 0, now);
        (_area, _track) = (found?.Area ?? _area, found?.Track ?? _track);
        NoteCounted(look.Counted);
        _mostFound = Math.Max(_mostFound, look.Found.Count);

        var stands = found is not null && _stood is { } stood && Overlap.StandsOver(stood, found.Area);
        var isStill = stands && look.SeesNobody;
        if (!isStill) (_stood, _stillSince, _stillAnswers) = (_area, now, 0);
        if (look.SeesNobody) _stillAnswers++;

        // Beside a sure person the model's count says nothing of this one.
        var isSeenByTheModel = look.Verdict is PersonVerdict.Maybe &&
                               look.Model is ModelSaid.Person or ModelSaid.Mismatch;
        if (IsSettled && (!stands || isSeenByTheModel)) (IsSettled, IsOwed) = (false, true);
        if (_toldAt is { } told && clock.GetElapsedTime(told) >= limits.ToldAgainAfter) IsOwed = true;
        IsSettled |= isStill && _stillAnswers >= MaybeLimits.AnswersToSettle &&
                     clock.GetElapsedTime(_stillSince) >= limits.SettledAfter;
    }

    /// <summary>Whether they are gone, now that this look didn't have them.</summary>
    public bool Miss(WeighedLook look)
    {
        // Without the finder, whoever the model sees may be this very one.
        var saysWhoIsThere = look.Model is ModelSaid.Nobody || look is { Model: ModelSaid.Person, HasLooked: true };
        if (!saysWhoIsThere) return false;

        _nobodyAnswers++;
        return look.HasLooked && _nobodyAnswers >= NobodyWhenGone &&
               !(_track is { } track && look.Followed.Contains(track));
    }

    /// <summary>
    /// Whether the person read already that whoever this may be is gone: no photo of them is newer than that, and none
    /// had more people than were told of.
    /// </summary>
    /// <param name="at">When the photo was taken that showed all of them gone; none when nobody was told so.</param>
    /// <param name="people">How many they were.</param>
    public bool WentWith(DateTimeOffset? at, int people) =>
        Photo?.TakenAt <= at && Math.Max(_most, _mostFound) <= people;

    /// <summary>The person was told that they may be there.</summary>
    public void NoteTold() => (IsOwed, _toldAt) = (false, clock.GetTimestamp());

    /// <summary>What the person hasn't read yet waits for them to be seen again.</summary>
    public void Hush() => IsOwed = false;

    /// <summary>Where they are, as the person reads it.</summary>
    /// <param name="alone">What is said of one nobody is beside.</param>
    /// <param name="besideOthers">What is said of one with sure people beside them.</param>
    public string Tell(RoomMessage alone, RoomMessage besideOthers)
    {
        var spot = _area is { } area ? StateWords.TellSpot(Sighting.SpotOf(area)) : "";
        var where = new WordsHoles(spot.Length == 0 ? "" : $", {spot}");
        return MessageText.Format(beside > 0 ? besideOthers : alone, where);
    }

    /// <summary>Somebody counted this many people in a photo they may be in.</summary>
    public void NoteCounted(int people) => _most = Math.Max(_most, people);

    /// <summary>
    /// How many are sure and how many there may be, for one with no place beside sure people; none for any other.
    /// </summary>
    public string? TellHowMany()
    {
        if (!IsOneMoreOfSome) return null;

        var many = new MaybeMoreHoles(CountWords.Tell(beside), Math.Max(_most, beside + 1));
        return MessageText.Format(RoomMessage.MaybeMore, many);
    }
}

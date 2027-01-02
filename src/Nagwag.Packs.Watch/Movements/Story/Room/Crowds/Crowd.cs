using LouisAgent.Abstractions.Messages;
using Nagwag.Packs.Watch.Messages.Room.Holes;
using Nagwag.Packs.Watch.Messages.Plain;
using Nagwag.Packs.Watch.Messages.Room;
using Nagwag.Packs.Watch.Movements.Story.Room.Choices;
using Nagwag.Packs.Watch.Movements.Story.Room.Maybe;
using Nagwag.Packs.Watch.Movements.Story.Room.Members;
using Nagwag.Packs.Watch.Movements.Story.Room.Telling;
using Nagwag.Packs.Watch.Reading.Story;
using Nagwag.Packs.Watch.Reading.Story.Choices;

namespace Nagwag.Packs.Watch.Movements.Story.Room.Crowds;

/// <summary>
/// Follows whether more people are there than are told of one by one. Of so many the person reads one number, and
/// nothing of each of them but a warning.
/// </summary>
/// <param name="untold">Where what is new of it goes.</param>
internal sealed class Crowd(UntoldSteps untold)
{
    /// <summary>The most people who are told of one by one.</summary>
    private const int MostNamed = 3;

    /// <summary>How many more there have to be before the number is told again.</summary>
    public const int GrowsBy = 3;

    /// <summary>How many looks in a row have to count few, since one may miscount.</summary>
    private const int LooksWhenOver = 2;

    /// <summary>The number that a new one is held against; none while nobody was told of.</summary>
    private int? _toldOf;
    private int _looksWithFew;
    private bool _isStillThereTold;

    /// <summary>Whether there is one.</summary>
    public bool IsThere { get; private set; }

    /// <summary>About how many people the newest look that could count them has.</summary>
    public int About { get; private set; }

    /// <summary>When the newest crowd was first seen; none before any.</summary>
    public DateTimeOffset? Since { get; private set; }

    /// <summary>Whether the next look has to say if it is over.</summary>
    public bool IsInDoubt => IsThere && _looksWithFew > 0;

    /// <summary>Whether so many people are one.</summary>
    public static bool IsOne(int people) => people > MostNamed;

    /// <summary>Takes in how many people a look has, before any of them is held against the visit.</summary>
    /// <param name="reading">What the look says.</param>
    /// <param name="counted">How many the verdict holds; none where no person finder looks.</param>
    /// <param name="at">When its picture was taken, in UTC.</param>
    public void Take(StoryReading reading, CountedPeople? counted, DateTimeOffset at)
    {
        if (Count(reading, counted) is not { } about) return;

        About = about;
        if (!IsOne(about))
        {
            _looksWithFew++;
            return;
        }

        if (!IsThere) Since = at;
        (IsThere, untold.IsOfACrowd, _looksWithFew) = (true, true, 0);
        if (_toldOf is { } before && about < before + GrowsBy) return;

        (_toldOf, _isStillThereTold) = (about, false);
        untold.DropCrowd();
        untold.Keep(new RoomStep(at, StepKind.Crowd, "", Tell(reading, counted)) { MustBeTold = true, People = about });
    }

    /// <summary>Ends it once it is over, after everybody of the look was held against the visit.</summary>
    /// <param name="at">When the look's picture was taken, in UTC.</param>
    /// <param name="isAnybodyHere">Whether anybody of the visit still counts as there.</param>
    /// <param name="isQuiet">Whether every sensor notices nothing, which bears the look out.</param>
    public void End(DateTimeOffset at, bool isAnybodyHere, bool isQuiet)
    {
        if (!IsThere || _looksWithFew < (isQuiet ? 1 : LooksWhenOver)) return;

        var isEverybodyGone = About == 0 && !isAnybodyHere;
        (IsThere, untold.IsOfACrowd, _toldOf) = (false, false, isEverybodyGone ? null : About);
        if (isEverybodyGone) untold.Keep(new RoomStep(at, StepKind.AllGone, "", "") { MustBeTold = true });
    }

    /// <summary>That they are still there, once for each number that was told; empty when that was said.</summary>
    public string TakeStillThere()
    {
        if (_isStillThereTold || IsInDoubt) return "";

        _isStillThereTold = true;
        return MessageText.Format(PlainMessage.CrowdStillThere);
    }

    /// <summary>About how many there are; none when the look can't tell if there are only a few.</summary>
    private static int? Count(StoryReading reading, CountedPeople? counted)
    {
        if (counted is not null) return counted.About;

        var isClear = reading is { Count: not null, MayBeMore: false };
        return isClear || IsOne(reading.MostPeople) ? reading.MostPeople : null;
    }

    /// <summary>"11 people, most of them in the middle", with a place once more than half are seen there.</summary>
    private string Tell(StoryReading reading, CountedPeople? counted)
    {
        List<StorySpot> spots = counted is { Places.Count: > 0 }
            ? [.. counted.Places.Select(Sighting.SpotOf)]
            : [.. reading.Persons.Select(person => person.Spot)];
        var people = CountWords.Tell(About);
        var all = Math.Max(About, spots.Count);
        var most = spots.GroupBy(spot => spot).FirstOrDefault(alike => alike.Count() * 2 > all);
        var where = most is null ? "" : StateWords.TellSpot(most.Key);
        if (where.Length == 0) return people;

        var holes = new WithHoles(people, where);
        return MessageText.Format(RoomMessage.MostOfThem, holes);
    }
}

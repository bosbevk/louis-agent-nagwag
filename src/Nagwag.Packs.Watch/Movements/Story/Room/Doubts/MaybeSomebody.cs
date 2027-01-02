using Nagwag.Packs.Watch.Marks;
using Nagwag.Packs.Watch.Movements.Story.Room.Maybe;
using Nagwag.Packs.Watch.Reading.Story;

namespace Nagwag.Packs.Watch.Movements.Story.Room.Doubts;

/// <summary>
/// Follows whether a look says that somebody may be there whom it can't point out, such as "a figure by the hedge".
/// </summary>
internal sealed class MaybeSomebody
{
    private bool _wasThere;
    private bool _wasUncounted;

    /// <summary>
    /// What this look says of one, empty when it only can't tell how many people there are. None when the look before
    /// left the same open, since a maybe that stays is no more news than a person who stays.
    /// </summary>
    /// <param name="reading">What the look says.</param>
    /// <param name="counted">How many the verdict holds for sure and for maybe; none where there is none.</param>
    /// <param name="wereThere">How many people were known to be there before it.</param>
    public string? TakeNew(StoryReading reading, CountedPeople? counted, int wereThere)
    {
        var words = Find(reading);
        // With somebody there already, one photo that can't be read says nothing new of them. One that shows somebody
        // for sure, and maybe another, does.
        var isUncounted = counted is null
            ? wereThere == 0 && (reading.Count is null || reading.MayBeMore)
            : counted is { Maybes: > 0, IsOpen: true } && (wereThere == 0 || counted.Sure > 0);
        var isThere = words.Length > 0;
        var isNew = (isThere && !_wasThere) || (isUncounted && !_wasUncounted);
        (_wasThere, _wasUncounted) = (isThere, isUncounted);
        return isNew ? words : null;
    }

    /// <summary>What a look says of somebody who may be there; empty when it says nothing of one.</summary>
    public static string Find(StoryReading reading)
    {
        var thing = reading.Others.Where(one => !one.IsAnimal).Select(one => $"{one.Name} {one.Does}".Trim())
            .FirstOrDefault(MarkKinds.MayMeanAPerson, "");
        if (thing.Length > 0) return thing;

        // Beside somebody who was pointed out, what can't be seen is mostly theirs, such as the man's face.
        return reading.Persons.Count == 0 && MarkKinds.MayMeanAPerson(reading.CannotSee) ? reading.CannotSee : "";
    }
}

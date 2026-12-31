using Nagwag.Packs.Watch.Marks.Checking;
using Nagwag.Packs.Watch.Movements.Story.Room.Maybe;
using Nagwag.Packs.Watch.Reading.Story;
using Nagwag.Packs.Watch.Reading.Story.Counting;

namespace Nagwag.Packs.Watch.Movements.Waking.Following.Judging.Looks;

/// <summary>Finds whoever a model wrote down twice in one description, who is no second person.</summary>
internal static class CopiedPeople
{
    /// <summary>
    /// The description without anybody it repeats word for word at the same place. When the finder or the short answer
    /// counts more than one, or either has no answer, everybody stays.
    /// </summary>
    public static StoryReading LeaveOut(StoryReading story, WeighedLook look, CountReading? count)
    {
        if (look is not { HasLooked: true, Found.Count: <= 1 } || count?.Count is not <= 1) return story;

        List<int> kept = [];
        for (var index = 0; index < story.Persons.Count; index++)
            if (!kept.Exists(before => IsCopy(story.Persons[before], story.Persons[index]))) kept.Add(index);
        if (kept.Count == story.Persons.Count) return story;

        return story with
        {
            // Any other count may still mean somebody whose entry was lost.
            Count = story.Count == story.Persons.Count ? kept.Count : story.Count,
            Persons = [.. kept.Select(index => story.Persons[index])],
            Marks = JudgedReading.KeepMarks(story.Marks, kept)
        };
    }

    private static bool IsCopy(StoryPerson one, StoryPerson other)
    {
        var isSamePlace = (one.Area, other.Area) switch
        {
            (null, null) => true,
            ({ } first, { } second) => Overlap.AreAlike(first, second),
            _ => false
        };
        return isSamePlace && FindingWords.TellOne(one) == FindingWords.TellOne(other);
    }
}

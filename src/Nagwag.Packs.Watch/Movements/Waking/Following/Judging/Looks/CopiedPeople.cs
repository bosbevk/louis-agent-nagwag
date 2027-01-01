using Nagwag.Packs.Watch.Marks.Checking;
using Nagwag.Packs.Watch.Movements.Story.Room.Maybe;
using Nagwag.Packs.Watch.Movements.Story.Room.Members;
using Nagwag.Packs.Watch.Reading.Story;
using Nagwag.Packs.Watch.Reading.Story.Counting;

namespace Nagwag.Packs.Watch.Movements.Waking.Following.Judging.Looks;

/// <summary>Finds whoever a model wrote down twice in one description, who is no second person.</summary>
internal static class CopiedPeople
{
    /// <summary>
    /// The description without anybody it repeats, while the short answer counts no more than one and the finder has no
    /// second one. A finder with no answer bears nobody out, so there the same place and deed make a repeat.
    /// </summary>
    public static StoryReading LeaveOut(StoryReading story, WeighedLook look, CountReading? count)
    {
        if (look.Found.Count > 1 || count?.Count is not <= 1) return story;

        // With no box to go by, the same place and deed are all there is, and a model easily takes a dress for a shirt.
        Func<StoryPerson, StoryPerson, bool> isCopy = look.HasLooked ? IsCopy : DoesTheSameThere;

        List<int> kept = [];
        for (var index = 0; index < story.Persons.Count; index++)
            if (!kept.Exists(before => isCopy(story.Persons[before], story.Persons[index]))) kept.Add(index);
        if (kept.Count == story.Persons.Count) return story;

        return story with
        {
            // Any other count may still mean somebody whose entry was lost.
            Count = story.Count == story.Persons.Count ? kept.Count : story.Count,
            Persons = [.. kept.Select(index => story.Persons[index])],
            Marks = JudgedReading.KeepMarks(story.Marks, kept)
        };
    }

    /// <summary>Whether all that is said of them is the same, their clothes too.</summary>
    private static bool IsCopy(StoryPerson one, StoryPerson other) =>
        IsSamePlace(one, other) && FindingWords.TellOne(one) == FindingWords.TellOne(other);

    /// <summary>Whether they do the same at the same place, whatever they wear.</summary>
    private static bool DoesTheSameThere(StoryPerson one, StoryPerson other) => one.Does.Length > 0 &&
        one.Spot == other.Spot && IsSamePlace(one, other) && StateOf(one) == StateOf(other);

    /// <summary>Where they are and what they do, in the words the person reads.</summary>
    private static string StateOf(StoryPerson person) => StateWords.Tell(Sighting.SightingOf(person));

    /// <summary>Whether their places are alike, or neither has one.</summary>
    private static bool IsSamePlace(StoryPerson one, StoryPerson other) => (one.Area, other.Area) switch
    {
        (null, null) => true,
        ({ } first, { } second) => Overlap.AreAlike(first, second),
        _ => false
    };
}

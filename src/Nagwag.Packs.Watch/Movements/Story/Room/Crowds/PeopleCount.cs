using Nagwag.Packs.Watch.Movements.Story.Room.Choices;
using Nagwag.Packs.Watch.Movements.Story.Room.Telling;
using Nagwag.Packs.Watch.Reading.Story;

namespace Nagwag.Packs.Watch.Movements.Story.Room.Crowds;

/// <summary>Follows how many people are known to be there, and notes when a look counts more than it lists.</summary>
/// <param name="untold">Where that goes.</param>
internal sealed class PeopleCount(UntoldSteps untold)
{
    /// <summary>The most people that were noted since a picture last showed everybody.</summary>
    public int Known { get; private set; }

    /// <summary>Takes in one look.</summary>
    /// <param name="reading">What it says.</param>
    /// <param name="at">When its picture was taken, in UTC.</param>
    /// <param name="isEverybody">Whether it clearly shows everybody.</param>
    /// <param name="missed">How many are missed for now. They still count, so they are no news when seen again.</param>
    /// <param name="gone">How many have gone with it.</param>
    public void Take(StoryReading reading, DateTimeOffset at, bool isEverybody, int missed, int gone)
    {
        // Those who are listed are told of one by one.
        if (reading.MostPeople > Math.Max(Known, reading.Persons.Count))
            untold.Note(null, at, StepKind.MorePeople, CountWords.Tell(reading.MostPeople), mustBeTold: true);
        Known = isEverybody ? reading.Persons.Count + missed : Math.Max(Known - gone, reading.MostPeople);
    }
}

using LouisAgent.Abstractions.Messages;
using Nagwag.Packs.Watch.Messages.Room;
using Nagwag.Packs.Watch.Messages.Room.Holes;
using Nagwag.Packs.Watch.Reading.People.Postures;
using Nagwag.Packs.Watch.Reading.Story.Choices;

namespace Nagwag.Packs.Watch.Movements.Story.Room.Members;

/// <summary>How one of a visit was, in a few words, such as "on the left, sitting, reads, holds: book".</summary>
internal static class StateWords
{
    /// <summary>All that is known of how they were; empty when nothing is.</summary>
    public static string Tell(Sighting seen)
    {
        var holds = new WordsHoles(seen.Holds ?? "");
        var held = holds.Words.Length == 0 ? "" : MessageText.Format(RoomMessage.Holds, holds);
        string[] known = [TellSpot(seen.Spot), seen.Posture.Tell(), seen.Does, held];
        // A model may put how somebody stands into what they do as well.
        return string.Join(", ", known.Where(words => words.Length > 0).Distinct(StringComparer.OrdinalIgnoreCase));
    }

    /// <summary>Where in the picture that is; empty when it can't be told.</summary>
    public static string TellSpot(StorySpot spot) => spot switch
    {
        StorySpot.Left => MessageText.Format(RoomMessage.OnTheLeft),
        StorySpot.Middle => MessageText.Format(RoomMessage.InTheMiddle),
        StorySpot.Right => MessageText.Format(RoomMessage.OnTheRight),
        _ => ""
    };
}

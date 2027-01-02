using LouisAgent.Abstractions.Messages;
using Nagwag.Packs.Watch.Messages.Scene;

namespace Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Sheets.Lines;

/// <summary>What stands in a part that lists nobody or nothing.</summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md">the framework's ADR 0040: records for values, classes for things</seealso>
internal sealed record EmptyWords(string People, string Things, string Happened, string Moved)
{
    /// <summary>
    /// The words for this whole scene: that none were seen only when it really has none, and that there was no room
    /// when it has some. Before the first photo none of it is known.
    /// </summary>
    public static EmptyWords Find(Scene whole)
    {
        return new EmptyWords(Tell(whole.People.Count, SceneMessage.NoneSeen),
            Tell(whole.Things.Count, SceneMessage.NoneSeen), Tell(whole.Happened.Count, SceneMessage.Nothing),
            Tell(whole.Moved.Count(move => move.Points.Any(point => point.Area is not null)),
                whole.KnowsWays ? SceneMessage.Nothing : SceneMessage.NotKnown));

        string Tell(int count, SceneMessage none)
        {
            if (count > 0) return MessageText.Format(SceneMessage.NoRoom);

            return MessageText.Format(whole.HasLooked ? none : SceneMessage.NotKnown);
        }
    }
}

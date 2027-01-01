using LouisAgent.Abstractions.Messages;
using Nagwag.Packs.Watch.Messages.Scene;
using Nagwag.Packs.Watch.Messages.Scene.Holes;
using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Choices;

namespace Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Parts;

/// <summary>When one of a scene was seen, in UTC, and whether they are still there.</summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md">the framework's ADR 0040: records for values, classes for things</seealso>
internal sealed record SceneSeen(DateTimeOffset Since, DateTimeOffset LastSeen, ScenePresence Presence)
{
    /// <summary>That in words, which the program knows for a fact.</summary>
    public SceneField Tell(Func<DateTimeOffset, string> tellTime)
    {
        var message = Presence switch
        {
            ScenePresence.Here => SceneMessage.HereSince,
            ScenePresence.SeenLeaving => SceneMessage.SeenLeaving,
            ScenePresence.Gone => SceneMessage.Gone,
            _ => SceneMessage.MayBeHidden
        };
        var times = new SeenHoles(tellTime(Since), tellTime(LastSeen));
        return new SceneField(SceneFieldName.Seen, MessageText.Format(message, times), SceneSource.Program);
    }
}

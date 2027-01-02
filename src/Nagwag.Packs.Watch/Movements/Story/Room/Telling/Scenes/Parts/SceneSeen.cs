using LouisAgent.Abstractions.Messages;
using Nagwag.Packs.Watch.Messages.Scene;
using Nagwag.Packs.Watch.Messages.Scene.Holes;
using Nagwag.Packs.Watch.Messages.Scene.Holes.Moves;
using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Choices;

namespace Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Parts;

/// <summary>When one of a scene was seen, in UTC, and whether they are still there.</summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md">the framework's ADR 0040: records for values, classes for things</seealso>
internal sealed record SceneSeen(DateTimeOffset Since, DateTimeOffset LastSeen, ScenePresence Presence)
{
    /// <summary>Which way they went, by the finder's boxes; empty when nobody knows or they aren't gone.</summary>
    public string Way { get; init; } = "";

    /// <summary>That in words, which the program knows for a fact.</summary>
    public SceneField Tell(Func<DateTimeOffset, string> tellTime)
    {
        var (since, lastSeen) = (tellTime(Since), tellTime(LastSeen));
        if (Way.Length > 0 && Presence is (ScenePresence.SeenLeaving or ScenePresence.Gone))
        {
            var gone = MessageText.Format(SceneMessage.GoneThatWay, new WayOutHoles(since, lastSeen, Way));
            return new SceneField(SceneFieldName.Seen, gone, SceneSource.Program);
        }

        var message = Presence switch
        {
            ScenePresence.Here => SceneMessage.HereSince,
            ScenePresence.SeenLeaving => SceneMessage.SeenLeaving,
            ScenePresence.Gone => SceneMessage.Gone,
            _ => SceneMessage.MayBeHidden
        };
        var times = new SeenHoles(since, lastSeen);
        return new SceneField(SceneFieldName.Seen, MessageText.Format(message, times), SceneSource.Program);
    }
}

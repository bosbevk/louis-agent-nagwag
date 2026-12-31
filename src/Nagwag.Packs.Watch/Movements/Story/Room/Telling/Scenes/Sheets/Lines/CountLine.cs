using LouisAgent.Abstractions.Messages;
using Nagwag.Packs.Watch.Messages.Scene;
using Nagwag.Packs.Watch.Messages.Scene.Holes;
using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Choices;

namespace Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Sheets.Lines;

/// <summary>How many people there are, such as "1 person, maybe 1 more".</summary>
internal static class CountLine
{
    /// <summary>
    /// The sure ones in the newest photo, and then the maybes and those who may be hidden. It never says that nobody
    /// is there, only that nobody was seen.
    /// </summary>
    public static string Tell(Scene scene, SceneLimits limits)
    {
        if (!scene.HasLooked) return MessageText.Format(SceneMessage.NotLookedYet);

        var sure = scene.People.Count(one =>
            one.Seen.Presence is ScenePresence.Here && one.Certainty is SceneCertainty.Sure);
        var maybe = scene.People.Count(one => one.Seen.Presence switch
        {
            ScenePresence.Here => one.Certainty is SceneCertainty.Maybe,
            ScenePresence.MayBeHidden => scene.Now - one.Seen.LastSeen <= limits.HiddenCounts,
            _ => false
        });

        var count = sure switch
        {
            0 => MessageText.Format(SceneMessage.NobodySeen),
            1 => MessageText.Format(SceneMessage.OnePerson),
            _ => MessageText.Format(SceneMessage.SomePeople, new SceneCountHoles(sure))
        };
        return maybe == 0
            ? count
            : $"{count}, {MessageText.Format(SceneMessage.MaybeMore, new SceneCountHoles(maybe))}";
    }
}

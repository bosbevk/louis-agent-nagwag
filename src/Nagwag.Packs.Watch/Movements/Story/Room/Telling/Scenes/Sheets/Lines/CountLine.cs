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

        var (ofSure, ofMaybe) = (new SceneCountHoles(sure), new SceneCountHoles(maybe));
        var count = sure switch
        {
            0 => MessageText.Format(scene.IsCounted ? SceneMessage.NobodySeen : SceneMessage.NotCounted),
            1 => MessageText.Format(SceneMessage.OnePerson),
            _ => MessageText.Format(SceneMessage.SomePeople, ofSure)
        };
        string[] parts =
        [
            count,
            .. maybe > 0 ? [MessageText.Format(SceneMessage.MaybeMore, ofMaybe)] : Array.Empty<string>(),
            .. sure > 0 && !scene.IsCounted ? [MessageText.Format(SceneMessage.NotKnownIfMore)] : Array.Empty<string>()
        ];
        return string.Join(", ", parts);
    }
}

using LouisAgent.Abstractions.Messages;
using Nagwag.Packs.Watch.Messages.Scene;
using Nagwag.Packs.Watch.Messages.Scene.Holes;
using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Choices;

namespace Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Sheets.Lines;

/// <summary>How many people there are, such as "1 person, maybe 1 more".</summary>
internal static class CountLine
{
    /// <summary>
    /// The sure ones in the newest photo, and then the maybes or those who may be hidden, whichever are more: a maybe
    /// may be the hidden one. It never says that nobody is there, only that nobody was seen.
    /// </summary>
    public static string Tell(Scene scene, SceneLimits limits)
    {
        if (!scene.HasLooked) return MessageText.Format(SceneMessage.NotLookedYet);
        if (scene.About is { } about)
            return MessageText.Format(SceneMessage.AboutPeople, new SceneCountHoles(about));

        var here = scene.People.Where(one => one.Seen.Presence is ScenePresence.Here).ToList();
        var sure = here.Count(one => one.Certainty is SceneCertainty.Sure) + scene.SureWithoutId;
        var hidden = scene.People.Count(one => one.Seen.Presence is ScenePresence.MayBeHidden &&
                                               scene.Now - one.Seen.LastSeen <= limits.HiddenCounts);
        var maybe = Math.Max(hidden,
            here.Count(one => one.Certainty is SceneCertainty.Maybe) + scene.MaybesWithoutId);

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

using LouisAgent.Abstractions.Messages;
using Nagwag.Packs.Watch.Messages.Scene;
using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Choices;
using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Entries;
using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Parts;

namespace Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Sheets.Lines;

/// <summary>What isn't known, on one line, worked out by the program from the scene.</summary>
internal static class UnknownLine
{
    /// <summary>As many whole parts as fit, those about who is there first. It says when there is more.</summary>
    /// <param name="scene">All of the scene.</param>
    /// <param name="doubted">Who may have become somebody else on their way.</param>
    /// <param name="tellTime">Writes a time as the person reads times.</param>
    /// <param name="limits">How much is told.</param>
    public static string Tell(Scene scene, IReadOnlySet<SceneId> doubted, Func<DateTimeOffset, string> tellTime,
        SceneLimits limits)
    {
        var parts = FindParts(scene, doubted, tellTime, limits).ToList();
        if (parts.Count == 0) return MessageText.Format(SceneMessage.NothingNoted);

        var more = MessageText.Format(SceneMessage.AndMore);
        var line = string.Join(", ", parts);
        while (line.Length > limits.UnknownLetters && parts.Count > 0)
        {
            parts.RemoveAt(parts.Count - 1);
            line = string.Join(", ", parts.Append(more));
        }

        return line;
    }

    private static IEnumerable<string> FindParts(Scene scene, IReadOnlySet<SceneId> doubted,
        Func<DateTimeOffset, string> tellTime, SceneLimits limits)
    {
        if (scene.StartedAt is { } start) yield return SceneWords.Fill(SceneMessage.WhatWasBefore, tellTime(start));

        var here = scene.People.Where(one => one.Seen.Presence is ScenePresence.Here).ToList();
        foreach (var maybe in here.Where(one => one.Certainty is SceneCertainty.Maybe))
            yield return SceneWords.Fill(SceneMessage.IfThere, maybe.Id.Tell());
        foreach (var id in FindIds(ScenePresence.Here).Where(doubted.Contains))
            yield return SceneWords.Fill(SceneMessage.IfTheSame, id.Tell());
        foreach (var person in here.Where(one => one.Hands is { AreSeen: false }))
            yield return SceneWords.Fill(SceneMessage.WhatIsHeld, person.Id.Tell());

        foreach (var id in FindIds(ScenePresence.MayBeHidden))
            yield return SceneWords.Fill(SceneMessage.WhereNow, id.Tell());

        var hidden = SceneWords.Take(scene.CannotSee, limits.WordsLetters);
        if (hidden.Length > 0) yield return SceneWords.Fill(SceneMessage.WhatIsHidden, hidden);

        // Whoever was seen last comes first.
        IEnumerable<SceneId> FindIds(ScenePresence presence) => scene.People.Concat<ISceneEntry>(scene.Animals)
            .Where(one => one.Seen.Presence == presence).OrderByDescending(one => one.Seen.LastSeen)
            .Select(one => one.Id);
    }
}

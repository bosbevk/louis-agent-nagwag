using LouisAgent.Abstractions.Messages;
using Nagwag.Packs.Watch.Messages.Scene;
using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Parts;

namespace Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Entries;

/// <summary>
/// What the Looking agent said of somebody's hands: nothing, that they are empty, or what is in them.
/// </summary>
/// <param name="AreSeen">Whether the hands could be seen.</param>
/// <param name="Thing">What is in them, in the model's words; empty for nothing.</param>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md">the framework's ADR 0040: records for values, classes for things</seealso>
internal sealed record SceneHands(bool AreSeen, string Thing)
{
    /// <summary>They couldn't be seen.</summary>
    public static SceneHands NotSeen { get; } = new(false, "");

    /// <summary>They were clearly seen, with nothing in them.</summary>
    public static SceneHands Empty { get; } = new(true, "");

    /// <summary>That in words. It never says that somebody carries nothing.</summary>
    public string Tell(int letters)
    {
        if (!AreSeen) return MessageText.Format(SceneMessage.HandsNotSeen);

        if (Thing.Length == 0) return MessageText.Format(SceneMessage.HandsEmpty);

        var thing = SceneWords.Take(Thing, letters);
        return thing.Length == 0
            ? MessageText.Format(SceneMessage.NotSeen)
            : SceneWords.Fill(SceneMessage.ThingLooksLike, thing);
    }
}

using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Choices;
using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Entries.Words;
using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Grounds.Placing;
using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Parts;
using Nagwag.Packs.Watch.Reading.People.Looks;

namespace Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Entries;

/// <summary>An animal of a scene.</summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md">the framework's ADR 0040: records for values, classes for things</seealso>
internal sealed record SceneAnimal(SceneId Id, SceneCertainty Certainty, SceneSeen Seen, ScenePlace Place)
    : ISceneEntry
{
    /// <summary>What it was called, such as "dog"; empty when nobody could tell.</summary>
    public string Name { get; init; } = "";

    /// <summary>Who called it that.</summary>
    public SceneSource NamedBy { get; init; } = SceneSource.LookingAgent;

    /// <inheritdoc />
    public ClothingColour Colour { get; init; } = ClothingColour.CannotTell;

    /// <summary>What it does, in the Looking agent's words.</summary>
    public string Does { get; init; } = "";

    /// <inheritdoc />
    public IReadOnlyList<SceneField> TellFields(Func<DateTimeOffset, string> tellTime, SceneLimits limits)
    {
        var does = SceneWords.TakeOrNotSeen(Does, limits.WordsLetters);
        return
        [
            Seen.Tell(tellTime), .. Place.Tell(), NameWords.Tell(Name, NamedBy, limits.WordsLetters),
            NameWords.TellColour(Colour), new SceneField(SceneFieldName.Seems, does, SceneSource.LookingAgent)
        ];
    }
}

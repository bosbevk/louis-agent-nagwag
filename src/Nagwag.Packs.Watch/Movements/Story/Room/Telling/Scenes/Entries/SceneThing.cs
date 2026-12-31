using LouisAgent.Abstractions.Messages;
using Nagwag.Packs.Watch.Messages.Scene;
using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Choices;
using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Entries.Words;
using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Grounds;
using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Grounds.Placing;
using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Parts;
using Nagwag.Packs.Watch.Reading.People.Looks;

namespace Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Entries;

/// <summary>A thing or a vehicle of a scene.</summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md">the framework's ADR 0040: records for values, classes for things</seealso>
internal sealed record SceneThing(SceneId Id, SceneCertainty Certainty, SceneSeen Seen, ScenePlace Place)
    : ISceneEntry
{
    /// <summary>What it was called, such as "backpack".</summary>
    public string Name { get; init; } = "";

    /// <summary>Who called it that. What RF-DETR alone thinks is the first to go when room is short.</summary>
    public SceneSource NamedBy { get; init; } = SceneSource.LookingAgent;

    /// <inheritdoc />
    public ClothingColour Colour { get; init; } = ClothingColour.CannotTell;

    /// <summary>Who seems to hold it; none when nobody can tell.</summary>
    public SceneId? HeldBy { get; init; }

    /// <inheritdoc />
    public IReadOnlyList<SceneField> TellFields(Func<DateTimeOffset, string> tellTime, SceneLimits limits)
    {
        var holder = HeldBy is { } id
            ? SceneWords.Fill(SceneMessage.SeemsHeldBy, id.Tell())
            : MessageText.Format(SceneMessage.NotKnown);

        // Its box is in somebody's hands, so it stands on nothing and its feet say nothing of how far it is.
        var place = HeldBy is null ? Place : Place with { Stand = SceneStand.NotKnown };
        return
        [
            Seen.Tell(tellTime), .. place.Tell(), NameWords.Tell(Name, NamedBy, limits.WordsLetters),
            NameWords.TellColour(Colour), new SceneField(SceneFieldName.HeldBy, holder, SceneSource.LookingAgent)
        ];
    }
}

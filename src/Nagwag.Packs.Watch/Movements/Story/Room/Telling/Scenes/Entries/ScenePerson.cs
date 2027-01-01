using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Choices;
using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Entries.Words;
using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Grounds.Placing;
using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Parts;
using Nagwag.Packs.Watch.Reading.People;
using Nagwag.Packs.Watch.Reading.People.Details;
using Nagwag.Packs.Watch.Reading.People.Looks;
using Nagwag.Packs.Watch.Reading.People.Postures;

namespace Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Entries;

/// <summary>A person of a scene, or what may be one.</summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md">the framework's ADR 0040: records for values, classes for things</seealso>
internal sealed record ScenePerson(SceneId Id, SceneCertainty Certainty, SceneSeen Seen, ScenePlace Place)
    : ISceneEntry
{
    /// <summary>Man, woman or child, when the Looking agent said so.</summary>
    public PersonWord Word { get; init; } = PersonWord.Person;

    /// <summary>What they wear; none when that wasn't seen.</summary>
    public PersonLooks? Looks { get; init; }

    /// <summary>Their hair, what is on their face and how old they look.</summary>
    public PersonDetails Details { get; init; } = PersonDetails.NotSeen;

    /// <summary>How they hold themselves.</summary>
    public PersonPosture Posture { get; init; } = PersonPosture.CannotTell;

    /// <summary>What they do, in the Looking agent's words.</summary>
    public string Does { get; init; } = "";

    /// <summary>What is in their hands; none where the scene says nothing of them.</summary>
    public SceneHands? Hands { get; init; } = SceneHands.NotSeen;

    /// <inheritdoc />
    public ClothingColour Colour => Looks?.Colour ?? ClothingColour.CannotTell;

    /// <inheritdoc />
    public IReadOnlyList<SceneField> TellFields(Func<DateTimeOffset, string> tellTime, SceneLimits limits)
    {
        var looks = LooksWords.Tell(Word, Looks, Details);
        var seems = SceneWords.TakeOrNotSeen($"{Posture.Tell()}, {Does}", limits.WordsLetters);
        List<SceneField> fields =
        [
            Seen.Tell(tellTime), .. Place.Tell(),
            new SceneField(SceneFieldName.LooksLike, looks, SceneSource.LookingAgent),
            new SceneField(SceneFieldName.Seems, seems, SceneSource.LookingAgent)
        ];
        if (Hands?.Tell(limits.WordsLetters) is { } holds)
            fields.Add(new SceneField(SceneFieldName.Holds, holds, SceneSource.LookingAgent));
        return fields;
    }
}

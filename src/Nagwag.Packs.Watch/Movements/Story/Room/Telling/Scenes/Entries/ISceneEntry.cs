using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Choices;
using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Grounds.Placing;
using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Parts;
using Nagwag.Packs.Watch.Reading.People.Looks;

namespace Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Entries;

/// <summary>Somebody, an animal or a thing in a scene.</summary>
internal interface ISceneEntry
{
    /// <summary>What it is called in the scene.</summary>
    SceneId Id { get; }

    /// <summary>Whether it is surely there.</summary>
    SceneCertainty Certainty { get; }

    /// <summary>When it was seen.</summary>
    SceneSeen Seen { get; }

    /// <summary>Where it is.</summary>
    ScenePlace Place { get; }

    /// <summary>The colour the Looking agent named, of the clothes for a person. None is read off a photo.</summary>
    ClothingColour Colour { get; }

    /// <summary>Every field in words. One that wasn't seen says so and is never left out.</summary>
    /// <param name="tellTime">Writes a time as the person reads times.</param>
    /// <param name="limits">How long a model's words may be.</param>
    IReadOnlyList<SceneField> TellFields(Func<DateTimeOffset, string> tellTime, SceneLimits limits);
}

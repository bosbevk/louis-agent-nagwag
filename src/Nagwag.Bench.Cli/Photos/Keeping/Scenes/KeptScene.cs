using System.Text.Json;
using System.Text.Json.Serialization;
using Nagwag.Devices.Contract.Time;
using Nagwag.Packs.Watch.Movements.Keeping;
using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Choices;

namespace Nagwag.Bench.Cli.Photos.Keeping.Scenes;

/// <summary>The scene of an event as one look left it.</summary>
/// <param name="At">When the look's photo was taken, in UTC.</param>
/// <param name="Photo">That photo's file, beside this one.</param>
/// <param name="Certainty">Maybe when the look leaves it open if somebody is there, and else sure.</param>
/// <param name="Json">The scene as an agent gets it as JSON.</param>
/// <param name="Text">The same in words.</param>
internal sealed record KeptScene(
    [property: JsonConverter(typeof(UtcTimeConverter))]
    DateTimeOffset At,
    string Photo,
    SceneCertainty Certainty,
    JsonElement Json,
    string Text)
{
    /// <summary>What is kept of this scene.</summary>
    public static KeptScene Of(PhotoScene scene, string photo) => new(scene.At, photo,
        scene.IsMaybe ? SceneCertainty.Maybe : SceneCertainty.Sure, JsonElement.Parse(scene.Json), scene.Text);
}

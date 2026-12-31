using LouisAgent.Abstractions.Messages;
using LouisAgent.Choices;
using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Packs.Watch.Messages.Scene;
using Nagwag.Packs.Watch.Messages.Scene.Holes;
using Nagwag.Packs.Watch.Movements.Story.Room.Members;
using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Choices;
using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Parts;
using Nagwag.Packs.Watch.Reading.Story.Choices;

namespace Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Grounds.Placing;

/// <summary>Where somebody or something is: by its box, or only by the Looking agent's word.</summary>
/// <param name="Spot">Which third of the picture.</param>
/// <param name="Area">The box; none when there is only a word.</param>
/// <param name="Stand">Where that is in the background.</param>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md">the framework's ADR 0040: records for values, classes for things</seealso>
internal sealed record ScenePlace(StorySpot Spot, ViewArea? Area, SceneStand Stand)
{
    /// <summary>The place of a box RF-DETR found.</summary>
    public static ScenePlace PlaceOf(ViewArea area, SceneBackground background) =>
        new(Sighting.SpotOf(area), area, background.FindStand(area));

    /// <summary>The place the Looking agent gave in a word, with no box to go by.</summary>
    public static ScenePlace GuessOf(StorySpot spot) => new(spot, null, SceneStand.NotKnown);

    /// <summary>Where one of a visit was: by the box RF-DETR drew, and only without one by the word.</summary>
    public static ScenePlace PlaceOf(Sighting seen, SceneBackground background) =>
        seen is { IsInABox: true, Area: { } area } ? PlaceOf(area, background) : GuessOf(seen.Spot);

    /// <summary>The place and where it is in the background, in words.</summary>
    public IReadOnlyList<SceneField> Tell()
    {
        var word = new SceneWordsHoles(Spot.Wire());
        var place = this switch
        {
            { Spot: StorySpot.CannotTell } => MessageText.Format(SceneMessage.NotSeen),
            { Area: null } => MessageText.Format(SceneMessage.Seems, word),
            _ => word.Words
        };
        var source = Area is null ? SceneSource.LookingAgent : SceneSource.RfDetr;
        return [new SceneField(SceneFieldName.Place, place, source), .. Stand.Tell()];
    }
}

using LouisAgent.Choices;
using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Packs.Watch.Movements.Recording.Finds;
using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Choices;
using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Entries;
using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Parts;
using Nagwag.Packs.Watch.Reading.Story.Choices;
using Nagwag.Packs.Watch.Spotting.Boxes;

namespace Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Forms.Pictured;

/// <summary>
/// The last box the person finder drew round each animal and vehicle of a visit. The scene itself has none of them,
/// since a model reads there only the third that the Looking agent named.
/// </summary>
internal sealed class FoundBoxes
{
    /// <summary>The least score of a vehicle that gets its box. A fainter one may be anything.</summary>
    private const double LeastScore = 0.3;

    /// <summary>How low in the picture the feet of one are who never had a box.</summary>
    private const double GuessedFeet = 0.8;

    /// <summary>How far apart two such stand in the same third.</summary>
    private const double GuessedApart = 0.08;

    private readonly Dictionary<SceneId, ViewArea> _last = [];

    /// <summary>Takes in what was found on the newest look's photo, for whoever that look shows.</summary>
    /// <param name="scene">The scene after the look.</param>
    /// <param name="at">When its photo was taken.</param>
    /// <param name="found">What was found on it; none while nothing looked.</param>
    public void Note(Scene scene, DateTimeOffset at, FoundInPhoto? found)
    {
        if (found is null) return;

        string[] others = [SpottedKind.Person.Wire(), SpottedKind.Vehicle.Wire()];
        Share(scene.Animals.Where(one => one.Seen.LastSeen == at).Select(one => (one.Name, (ISceneEntry)one)),
            [.. found.Boxes.Where(box => !others.Contains(box.Kind))]);
        var vehicles = scene.Things.Where(one => one.Id.Kind is SceneIdKind.Vehicle && one.Seen.LastSeen == at);
        Share(vehicles.Select(one => (one.Name, (ISceneEntry)one)),
            [.. (found.Vehicles ?? []).Where(box => box.Sure >= LeastScore)]);
    }

    /// <summary>
    /// Each of them in their last box, or in the third the Looking agent named when they never had one. Whoever has no
    /// place at all is left out.
    /// </summary>
    public IEnumerable<(ISceneEntry Entry, ViewArea Area)> Place(IEnumerable<ISceneEntry> entries)
    {
        var guessed = new Dictionary<StorySpot, int>();
        foreach (var one in entries)
        {
            if ((one.Place.Area ?? _last.GetValueOrDefault(one.Id)) is { } area) yield return (one, area);
            else if (one.Place.Spot is not StorySpot.CannotTell and var spot)
            {
                var before = guessed.GetValueOrDefault(spot);
                guessed[spot] = before + 1;
                yield return (one, Guess(one, spot, before));
            }
        }
    }

    /// <summary>A place on the ground of that third, beside as many others who were put there before.</summary>
    private static ViewArea Guess(ISceneEntry entry, StorySpot spot, int before)
    {
        var (wide, high) = entry switch
        {
            ScenePerson => (0.07, 0.35),
            SceneAnimal => (0.1, 0.14),
            { Id.Kind: SceneIdKind.Vehicle } => (0.22, 0.22),
            _ => (0.05, 0.09)
        };
        var middle = spot switch
        {
            StorySpot.Left => 1.0 / 6,
            StorySpot.Right => 5.0 / 6,
            _ => 0.5
        };
        return new ViewArea(Math.Max(0, middle - wide / 2 - before * GuessedApart), GuessedFeet - high, wide, high);
    }

    /// <summary>Gives each of them a box of their own: one of their name before another, and then the surest.</summary>
    private void Share(IEnumerable<(string Name, ISceneEntry Entry)> seen, List<PhotoFind> boxes)
    {
        foreach (var (name, entry) in seen)
        {
            var mine = boxes.Where(box => PhotoThirds.Reaches(box.Area, entry.Place.Spot))
                .OrderByDescending(box => name.Contains(box.Kind, StringComparison.OrdinalIgnoreCase))
                .ThenByDescending(box => box.Sure).FirstOrDefault();
            if (mine is null) continue;

            _last[entry.Id] = mine.Area;
            boxes.Remove(mine);
        }
    }
}

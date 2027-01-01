using LouisAgent.Choices;
using Nagwag.Packs.Watch.Spotting.Answers;
using Nagwag.Packs.Watch.Spotting.Boxes;
using Nagwag.Packs.Watch.Spotting.Stills;

namespace Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Moves.Ways;

/// <summary>What was found on the photo of this time.</summary>
/// <param name="At">When the photo was taken, in UTC.</param>
/// <param name="Finds">What the finder said of it; none when it gave no answer in time.</param>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md">the framework's ADR 0040: records for values, classes for things</seealso>
internal sealed record FoundAt(DateTimeOffset At, StillFinds? Finds)
{
    /// <summary>
    /// The people and the vehicles on it. The vehicles come from the list of things, where each is in once; the
    /// finder's own list of vehicles may hold one car as two.
    /// </summary>
    public IReadOnlyList<SpottedBox> ListBoxes()
    {
        if (Finds?.Answer is not Spotted spotted) return [];

        var vehicles = spotted.Things.Where(thing => thing.Kind.IsVehicle())
            .Select(thing => new SpottedBox(SpottedKind.Vehicle, thing.Area, thing.Score) { Name = thing.Kind.Wire() });
        return [.. spotted.Boxes.Where(box => box.Kind is SpottedKind.Person), .. vehicles];
    }
}

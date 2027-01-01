using LouisAgent.Choices;
using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Packs.Watch.Spotting.Boxes;

namespace Nagwag.Packs.Watch.Movements.Recording.Finds;

/// <summary>One thing the program that finds people and animals saw in a photo.</summary>
/// <param name="Kind">What it is, in that program's own fixed word.</param>
/// <param name="Sure">How sure it is, from 0 to 1.</param>
/// <param name="Area">Where in the photo.</param>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md">the framework's ADR 0040: records for values, classes for things</seealso>
public sealed record PhotoFind(string Kind, double Sure, ViewArea Area)
{
    /// <summary>The least score of a vehicle that gets a box. Fainter ones only bear out a model's word.</summary>
    public const double LeastVehicleScore = 0.3;

    /// <summary>What is in this box: an animal or a vehicle by its own name where it has one.</summary>
    public static PhotoFind Of(SpottedBox box)
    {
        var kind = box.Animal?.Wire() ?? box.Kind.Wire();
        return new PhotoFind(box.Name.Length > 0 ? box.Name : kind, box.Score, box.Area);
    }

    /// <summary>The same for a thing, by its own name.</summary>
    public static PhotoFind Of(SpottedThing thing) => new(thing.Kind.Wire(), thing.Score, thing.Area);
}

using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Packs.Watch.Reading.People.Looks;
using Nagwag.Packs.Watch.Reading.Story.Choices;

namespace Nagwag.Packs.Watch.Reading.Story;

/// <summary>
/// An animal or a thing in the newest picture, as the short form has it. The words are text from outside.
/// </summary>
/// <param name="Kind">What it is.</param>
/// <param name="Name">What the model calls it; empty when it gave no name.</param>
/// <param name="Colour">Its main colour, by the same words as clothes have.</param>
/// <param name="Size">How big it is.</param>
/// <param name="Like">The number of the one on the list it is; none when the model didn't say.</param>
/// <param name="IsAnotherOne">Whether the picture clearly shows one that isn't on the list.</param>
/// <param name="Spot">Where across the picture it is.</param>
/// <param name="Area">The place itself; none when the model gave none that can be used.</param>
/// <param name="Does">What it does or how it stands; empty when it says nothing of that.</param>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md">the framework's ADR 0040: records for values, classes for things</seealso>
public sealed record StoryOther(OtherKind Kind, string Name, ClothingColour Colour, OtherSize Size, int? Like,
    bool IsAnotherOne, StorySpot Spot, ViewArea? Area, string Does)
{
    /// <summary>Whether it is an animal.</summary>
    public bool IsAnimal => Kind is OtherKind.Cat or OtherKind.Dog or OtherKind.OtherAnimal;

    /// <summary>What bears out that it is a vehicle; it says nothing of anything else.</summary>
    public VehicleProof Proof { get; init; }

    /// <summary>
    /// Whether it is a vehicle that came: something that looks for them is sure of it, and found none at all before.
    /// </summary>
    public bool HasCome { get; init; }

    /// <summary>That it is something, for a log say, and nothing of it.</summary>
    public override string ToString() => nameof(StoryOther);
}

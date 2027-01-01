using LouisAgent.Choices;

namespace Nagwag.Packs.Watch.Spotting.Boxes;

/// <summary>The things a spotter knows by name, each with its own word for it.</summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0024-choices-are-enums.md">the framework's ADR 0024: choices are enums</seealso>
public enum ThingKind
{
    /// <summary>A bicycle.</summary>
    [WireName("bicycle")] Bicycle,

    /// <summary>A car.</summary>
    [WireName("car")] Car,

    /// <summary>A motorcycle.</summary>
    [WireName("motorcycle")] Motorcycle,

    /// <summary>A bus.</summary>
    [WireName("bus")] Bus,

    /// <summary>A truck. A bakkie is one too, or a car.</summary>
    [WireName("truck")] Truck,

    /// <summary>A backpack.</summary>
    [WireName("backpack")] Backpack,

    /// <summary>A handbag.</summary>
    [WireName("handbag")] Handbag,

    /// <summary>A suitcase.</summary>
    [WireName("suitcase")] Suitcase,

    /// <summary>An umbrella.</summary>
    [WireName("umbrella")] Umbrella,

    /// <summary>A phone.</summary>
    [WireName("cell phone")] CellPhone,

    /// <summary>A laptop.</summary>
    [WireName("laptop")] Laptop,

    /// <summary>A bottle.</summary>
    [WireName("bottle")] Bottle,

    /// <summary>A television, or another screen.</summary>
    [WireName("tv")] Tv,

    /// <summary>A chair.</summary>
    [WireName("chair")] Chair,

    /// <summary>A bench.</summary>
    [WireName("bench")] Bench,

    /// <summary>A plant in a pot.</summary>
    [WireName("potted plant")] PottedPlant,

    /// <summary>A knife.</summary>
    [WireName("knife")] Knife,

    /// <summary>A bat to hit a ball with.</summary>
    [WireName("baseball bat")] BaseballBat
}

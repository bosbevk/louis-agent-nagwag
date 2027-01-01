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
    [WireName("truck")] Truck
}

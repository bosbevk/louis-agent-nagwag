using LouisAgent.Choices;

namespace Nagwag.Packs.Watch.Marks;

/// <summary>What a mark on a photo is round.</summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0024-choices-are-enums.md">the framework's ADR 0024: choices are enums</seealso>
public enum MarkKind
{
    /// <summary>Somebody who is not clearly a man, a woman or a child.</summary>
    [WireName("person")] Person,

    /// <summary>A man.</summary>
    [WireName("man")] Man,

    /// <summary>A woman.</summary>
    [WireName("woman")] Woman,

    /// <summary>A child.</summary>
    [WireName("child")] Child,

    /// <summary>An animal.</summary>
    [WireName("animal")] Animal,

    /// <summary>A vehicle.</summary>
    [WireName("vehicle")] Vehicle,

    /// <summary>Some writing.</summary>
    [WireName("writing")] Writing,

    /// <summary>Anything else.</summary>
    [WireName("thing")] Thing
}

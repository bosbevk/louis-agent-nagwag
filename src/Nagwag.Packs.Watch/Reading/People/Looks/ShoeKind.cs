using LouisAgent.Choices;

namespace Nagwag.Packs.Watch.Reading.People.Looks;

/// <summary>What somebody has on their feet.</summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0024-choices-are-enums.md">the framework's ADR 0024: choices are enums</seealso>
public enum ShoeKind
{
    /// <summary>Boots.</summary>
    [WireName("boots")] Boots,

    /// <summary>Shoes.</summary>
    [WireName("shoes")] Shoes,

    /// <summary>Sandals.</summary>
    [WireName("sandals")] Sandals,

    /// <summary>Nothing.</summary>
    [WireName("barefoot")] Barefoot,

    /// <summary>The picture doesn't show it clearly.</summary>
    [WireName("cannot_tell")] CannotTell
}

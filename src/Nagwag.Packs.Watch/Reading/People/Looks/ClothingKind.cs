using LouisAgent.Choices;

namespace Nagwag.Packs.Watch.Reading.People.Looks;

/// <summary>What somebody wears over the upper part of their body.</summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0024-choices-are-enums.md">the framework's ADR 0024: choices are enums</seealso>
public enum ClothingKind
{
    /// <summary>A coat.</summary>
    [WireName("coat")] Coat,

    /// <summary>A jacket.</summary>
    [WireName("jacket")] Jacket,

    /// <summary>A hoodie.</summary>
    [WireName("hoodie")] Hoodie,

    /// <summary>A shirt.</summary>
    [WireName("shirt")] Shirt,

    /// <summary>A dress.</summary>
    [WireName("dress")] Dress,

    /// <summary>An overall.</summary>
    [WireName("overall")] Overall,

    /// <summary>Something else.</summary>
    [WireName("other")] Other,

    /// <summary>The picture doesn't show it clearly.</summary>
    [WireName("cannot_tell")] CannotTell
}

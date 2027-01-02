using LouisAgent.Choices;

namespace Nagwag.Packs.Watch.Spotting.Boxes;

/// <summary>The animals a spotter knows by name.</summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0024-choices-are-enums.md">the framework's ADR 0024: choices are enums</seealso>
public enum AnimalKind
{
    /// <summary>A bird.</summary>
    [WireName("bird")] Bird,

    /// <summary>A cat.</summary>
    [WireName("cat")] Cat,

    /// <summary>A dog.</summary>
    [WireName("dog")] Dog,

    /// <summary>A horse.</summary>
    [WireName("horse")] Horse,

    /// <summary>A sheep.</summary>
    [WireName("sheep")] Sheep,

    /// <summary>A cow.</summary>
    [WireName("cow")] Cow,

    /// <summary>An elephant.</summary>
    [WireName("elephant")] Elephant,

    /// <summary>A bear.</summary>
    [WireName("bear")] Bear,

    /// <summary>A zebra.</summary>
    [WireName("zebra")] Zebra,

    /// <summary>A giraffe.</summary>
    [WireName("giraffe")] Giraffe
}

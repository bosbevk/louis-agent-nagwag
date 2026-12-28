using LouisAgent.Choices;

namespace Nagwag.Packs.Watch.Reading.People.Looks;

/// <summary>The colour of that clothing.</summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0024-choices-are-enums.md">the framework's ADR 0024: choices are enums</seealso>
public enum ClothingColour
{
    /// <summary>Black.</summary>
    [WireName("black")] Black,

    /// <summary>White.</summary>
    [WireName("white")] White,

    /// <summary>Grey.</summary>
    [WireName("grey")] Grey,

    /// <summary>Brown.</summary>
    [WireName("brown")] Brown,

    /// <summary>Red.</summary>
    [WireName("red")] Red,

    /// <summary>Orange.</summary>
    [WireName("orange")] Orange,

    /// <summary>Yellow.</summary>
    [WireName("yellow")] Yellow,

    /// <summary>Green.</summary>
    [WireName("green")] Green,

    /// <summary>Blue.</summary>
    [WireName("blue")] Blue,

    /// <summary>Purple.</summary>
    [WireName("purple")] Purple,

    /// <summary>Pink.</summary>
    [WireName("pink")] Pink,

    /// <summary>More than one, and none that stands out.</summary>
    [WireName("mixed")] Mixed,

    /// <summary>The picture doesn't show it clearly, as one without colour doesn't.</summary>
    [WireName("cannot_tell")] CannotTell
}

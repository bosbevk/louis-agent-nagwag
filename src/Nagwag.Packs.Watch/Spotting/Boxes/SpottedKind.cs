using LouisAgent.Choices;

namespace Nagwag.Packs.Watch.Spotting.Boxes;

/// <summary>What a box is drawn round.</summary>
public enum SpottedKind
{
    /// <summary>A person.</summary>
    [WireName("person")] Person,

    /// <summary>An animal.</summary>
    [WireName("animal")] Animal
}

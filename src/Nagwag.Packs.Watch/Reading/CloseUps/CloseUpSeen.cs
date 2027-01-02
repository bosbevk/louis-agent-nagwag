using LouisAgent.Choices;

namespace Nagwag.Packs.Watch.Reading.CloseUps;

/// <summary>What a model sees on one close-up.</summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0024-choices-are-enums.md">the framework's ADR 0024: choices are enums</seealso>
public enum CloseUpSeen
{
    /// <summary>A person.</summary>
    [WireName("person")] Person,

    /// <summary>An animal.</summary>
    [WireName("animal")] Animal,

    /// <summary>A thing.</summary>
    [WireName("thing")] Thing,

    /// <summary>It can't be made out.</summary>
    [WireName("unclear")] Unclear
}

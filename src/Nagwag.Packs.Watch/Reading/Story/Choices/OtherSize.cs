using LouisAgent.Choices;

namespace Nagwag.Packs.Watch.Reading.Story.Choices;

/// <summary>How big an animal or a thing is, for what it is.</summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0024-choices-are-enums.md">the framework's ADR 0024: choices are enums</seealso>
public enum OtherSize
{
    /// <summary>Small.</summary>
    [WireName("small")] Small,

    /// <summary>Neither small nor large.</summary>
    [WireName("medium")] Medium,

    /// <summary>Large.</summary>
    [WireName("large")] Large,

    /// <summary>The picture doesn't let it tell.</summary>
    [WireName("cannot_tell")] CannotTell
}

using LouisAgent.Choices;

namespace Nagwag.Packs.Watch.Reading.Story.Choices;

/// <summary>Where across the picture somebody or something is, in one fixed word.</summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0024-choices-are-enums.md">the framework's ADR 0024: choices are enums</seealso>
public enum StorySpot
{
    /// <summary>The left of the picture.</summary>
    [WireName("left")] Left,

    /// <summary>The middle of it.</summary>
    [WireName("middle")] Middle,

    /// <summary>The right of it.</summary>
    [WireName("right")] Right,

    /// <summary>The picture doesn't let it tell.</summary>
    [WireName("cannot_tell")] CannotTell
}

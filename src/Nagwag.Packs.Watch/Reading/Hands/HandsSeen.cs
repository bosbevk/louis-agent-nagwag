using LouisAgent.Choices;

namespace Nagwag.Packs.Watch.Reading.Hands;

/// <summary>Whether somebody's hands are seen, and whether something is in them.</summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0024-choices-are-enums.md">the framework's ADR 0024: choices are enums</seealso>
public enum HandsSeen
{
    /// <summary>A hand is dark, blurred, hidden or outside the picture.</summary>
    [WireName("can not see")] CanNotSee,

    /// <summary>A hand has a thing in it.</summary>
    [WireName("holds something")] HoldsSomething,

    /// <summary>Both hands are clearly open and empty.</summary>
    [WireName("empty")] Empty
}

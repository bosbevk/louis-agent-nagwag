using LouisAgent.Choices;

namespace Nagwag.Packs.Watch.Reading.Story.Counting;

/// <summary>Whether a photo shows enough to say that nobody is there.</summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0024-choices-are-enums.md">the framework's ADR 0024: choices are enums</seealso>
public enum PhotoClearness
{
    /// <summary>It does.</summary>
    [WireName("clear")] Clear,

    /// <summary>It is too dark for that.</summary>
    [WireName("too_dark")] TooDark,

    /// <summary>It is too blurred for that.</summary>
    [WireName("too_blurred")] TooBlurred
}

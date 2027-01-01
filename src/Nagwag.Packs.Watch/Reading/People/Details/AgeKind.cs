using LouisAgent.Choices;

namespace Nagwag.Packs.Watch.Reading.People.Details;

/// <summary>How old somebody looks, which is never how old they are.</summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0024-choices-are-enums.md">the framework's ADR 0024: choices are enums</seealso>
public enum AgeKind
{
    /// <summary>A child.</summary>
    [WireName("child")] Child,

    /// <summary>A teenager.</summary>
    [WireName("teenager")] Teenager,

    /// <summary>An adult.</summary>
    [WireName("adult")] Adult,

    /// <summary>Old.</summary>
    [WireName("old")] Old,

    /// <summary>The picture doesn't show it clearly.</summary>
    [WireName("cannot_tell")] CannotTell
}

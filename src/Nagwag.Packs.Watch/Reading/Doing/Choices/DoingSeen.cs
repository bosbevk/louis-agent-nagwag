using LouisAgent.Choices;

namespace Nagwag.Packs.Watch.Reading.Doing.Choices;

/// <summary>Whether the photos show what is done.</summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0024-choices-are-enums.md">the framework's ADR 0024: choices are enums</seealso>
public enum DoingSeen
{
    /// <summary>They show it.</summary>
    [WireName("clear")] Clear,

    /// <summary>They don't, which is never the same as nothing happening.</summary>
    [WireName("cannot_tell")] CannotTell
}

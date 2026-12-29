using LouisAgent.Choices;

namespace Nagwag.Packs.Watch.Reading.Doing.Choices;

/// <summary>Who did it, by where they are in the last small photo they are seen in.</summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0024-choices-are-enums.md">the framework's ADR 0024: choices are enums</seealso>
public enum DoingWho
{
    /// <summary>The one person there.</summary>
    [WireName("only")] Only,

    /// <summary>The person on the left.</summary>
    [WireName("left")] Left,

    /// <summary>The person in the middle.</summary>
    [WireName("middle")] Middle,

    /// <summary>The person on the right.</summary>
    [WireName("right")] Right,

    /// <summary>An animal.</summary>
    [WireName("animal")] Animal,

    /// <summary>The photos don't let it tell.</summary>
    [WireName("cannot_tell")] CannotTell
}

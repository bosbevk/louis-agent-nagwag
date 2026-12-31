using LouisAgent.Choices;

namespace Nagwag.Packs.Watch.Reading.CloseUps;

/// <summary>Whether a model sees any person, asked beside the count where no close-up goes along.</summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0024-choices-are-enums.md">the framework's ADR 0024: choices are enums</seealso>
public enum SomebodySeen
{
    /// <summary>It does.</summary>
    [WireName("yes")] Yes,

    /// <summary>It doesn't.</summary>
    [WireName("no")] No,

    /// <summary>It can't tell.</summary>
    [WireName("cannot_tell")] CannotTell
}

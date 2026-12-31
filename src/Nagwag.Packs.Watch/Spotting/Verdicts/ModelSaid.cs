using LouisAgent.Choices;

namespace Nagwag.Packs.Watch.Spotting.Verdicts;

/// <summary>What a model says of people, all it answered together.</summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0024-choices-are-enums.md">the framework's ADR 0024: choices are enums</seealso>
public enum ModelSaid
{
    /// <summary>It can't tell, or gave no answer.</summary>
    [WireName("cannot_tell")] CannotTell,

    /// <summary>It sees nobody.</summary>
    [WireName("nobody")] Nobody,

    /// <summary>It says one thing in one place and another in the next.</summary>
    [WireName("mismatch")] Mismatch,

    /// <summary>It sees a person.</summary>
    [WireName("person")] Person
}

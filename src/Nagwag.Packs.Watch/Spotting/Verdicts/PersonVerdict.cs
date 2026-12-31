using LouisAgent.Choices;

namespace Nagwag.Packs.Watch.Spotting.Verdicts;

/// <summary>What the program makes of a photo once both had their say, from the least to the most.</summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0024-choices-are-enums.md">the framework's ADR 0024: choices are enums</seealso>
public enum PersonVerdict
{
    /// <summary>Nobody was seen.</summary>
    [WireName("nobody")] Nobody,

    /// <summary>Somebody may be there.</summary>
    [WireName("maybe")] Maybe,

    /// <summary>A person was seen.</summary>
    [WireName("person")] Person
}

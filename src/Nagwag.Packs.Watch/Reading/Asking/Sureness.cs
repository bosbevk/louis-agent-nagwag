using LouisAgent.Choices;

namespace Nagwag.Packs.Watch.Reading.Asking;

/// <summary>How sure a model says it is of its answer about a picture. It is what it says, never proof.</summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0024-choices-are-enums.md">the framework's ADR 0024: choices are enums</seealso>
public enum Sureness
{
    /// <summary>It says it sees it plainly.</summary>
    [WireName("sure")] Sure,

    /// <summary>It says it is likely so.</summary>
    [WireName("fairly_sure")] FairlySure,

    /// <summary>It says it may well be something else.</summary>
    [WireName("not_sure")] NotSure
}

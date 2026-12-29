using LouisAgent.Choices;

namespace Nagwag.Bench.Checks.Looks;

/// <summary>Which of the two looks at a photo it is, as its marked copy is named for it.</summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0024-choices-are-enums.md">the framework's ADR 0024: choices are enums</seealso>
public enum LookKind
{
    /// <summary>The first sight of a small copy.</summary>
    [WireName("quick")] Quick,

    /// <summary>The full reading, with each person listed.</summary>
    [WireName("full")] Full
}

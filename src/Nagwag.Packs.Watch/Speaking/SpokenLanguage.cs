using LouisAgent.Choices;

namespace Nagwag.Packs.Watch.Speaking;

/// <summary>A language Nagwag speaks. Each has a voice of its own, which a person chooses and never the AI.</summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0024-choices-are-enums.md">the framework's ADR 0024: choices are enums</seealso>
public enum SpokenLanguage
{
    /// <summary>Afrikaans.</summary>
    [WireName("afrikaans")] Afrikaans,

    /// <summary>English.</summary>
    [WireName("english")] English
}

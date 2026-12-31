using LouisAgent.Choices;

namespace Nagwag.Bench.Checks.Scenes.Asking;

/// <summary>In which form a written scene goes to the model.</summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0024-choices-are-enums.md">the framework's ADR 0024: choices are enums</seealso>
public enum AskedForm
{
    /// <summary>As plain text.</summary>
    [WireName("text")] Text,

    /// <summary>As JSON.</summary>
    [WireName("json")] Json,

    /// <summary>As a drawing.</summary>
    [WireName("svg")] Svg,

    /// <summary>In all three, one under the other.</summary>
    [WireName("all")] All,

    /// <summary>As plain text with the drawing under it.</summary>
    [WireName("text+svg")] TextAndSvg
}

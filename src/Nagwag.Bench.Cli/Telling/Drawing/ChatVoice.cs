using LouisAgent.Choices;

namespace Nagwag.Bench.Cli.Telling.Drawing;

/// <summary>How a text of the chat's own is meant, which decides its mark and its colour.</summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0024-choices-are-enums.md">the framework's ADR 0024: choices are enums</seealso>
internal enum ChatVoice
{
    /// <summary>The Eye says something it is sure of.</summary>
    [WireName("sure")] Sure,

    /// <summary>The Eye says something it isn't sure of.</summary>
    [WireName("unsure")] Unsure,

    /// <summary>Something is wrong, such as a photo that was lost.</summary>
    [WireName("wrong")] Wrong,

    /// <summary>What a sensor noticed.</summary>
    [WireName("sensor")] Sensor
}

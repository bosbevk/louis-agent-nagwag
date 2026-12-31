using LouisAgent.Choices;

namespace Nagwag.Bench.Cli.Telling.Blocks;

/// <summary>Who gives the person the answer about a photo.</summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0024-choices-are-enums.md">the framework's ADR 0024: choices are enums</seealso>
internal enum Answerer
{
    /// <summary>The AI that is woken.</summary>
    [WireName("Manager")] Manager,

    /// <summary>The program itself, when that AI is late or nobody is sure.</summary>
    [WireName("Program")] Program
}

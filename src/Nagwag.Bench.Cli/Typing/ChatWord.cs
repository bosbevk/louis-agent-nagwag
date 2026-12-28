using LouisAgent.Choices;

namespace Nagwag.Bench.Cli.Typing;

/// <summary>A word that means something to the program itself when a person types it alone.</summary>
internal enum ChatWord
{
    /// <summary>The chat ends, whatever the Eye does.</summary>
    [WireName("exit")] Exit,

    /// <summary>No line and no photo comes by itself.</summary>
    [WireName("quiet")] Quiet,

    /// <summary>They come again.</summary>
    [WireName("listen")] Listen
}

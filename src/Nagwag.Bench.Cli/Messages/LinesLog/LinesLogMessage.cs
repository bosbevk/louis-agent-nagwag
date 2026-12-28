using System.ComponentModel;
using LouisAgent.Abstractions.Messages;
using Nagwag.Bench.Cli.Messages.LinesLog.Holes;

namespace Nagwag.Bench.Cli.Messages.LinesLog;

/// <summary>
/// What the log keeps of the chat's lines: of a line it couldn't say, never its words, and of the line to the Eye,
/// what ssh wrote.
/// </summary>
public enum LinesLogMessage
{
    [Description("A line of the chat's own was lost to a fault of ours ({Fault}). The lines go on.")]
    [Holes(typeof(LineFaultHoles))]
    LineLost,

    [Description("The chat's own lines stopped for a fault of ours ({Fault}). Open the chat again to have them back.")]
    [Holes(typeof(LineFaultHoles))]
    LinesEnded,

    [Description("ssh, on the line to the Eye, wrote: {Said}")]
    [Holes(typeof(SshSaidHoles))]
    SshSaid,

    [Description("The line to the Eye dropped, so it is opened again.")]
    LineDropped,

    [Description("The line to the Eye is open again.")]
    LineOpenedAgain,

    [Description("This program ships no yes to this Eye's tools, whose hash is {Hash}. It was refused: {Said}")]
    [Holes(typeof(UnknownEyeHoles))]
    UnknownEye
}

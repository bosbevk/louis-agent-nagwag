using System.ComponentModel;
using LouisAgent.Abstractions.Messages;
using Nagwag.Bench.Cli.Messages.LinesLog.Holes;

namespace Nagwag.Bench.Cli.Messages.LinesLog;

/// <summary>What the log keeps of a line the chat couldn't say. None holds the line's own words.</summary>
public enum LinesLogMessage
{
    [Description("A line of the chat's own was lost to a fault of ours ({Fault}). The lines go on.")]
    [Holes(typeof(LineFaultHoles))]
    LineLost,

    [Description("The chat's own lines stopped for a fault of ours ({Fault}). Open the chat again to have them back.")]
    [Holes(typeof(LineFaultHoles))]
    LinesEnded
}

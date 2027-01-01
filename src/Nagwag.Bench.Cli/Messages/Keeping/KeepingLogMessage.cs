using System.ComponentModel;
using LouisAgent.Abstractions.Messages;
using Nagwag.Bench.Cli.Messages.Keeping.Holes;

namespace Nagwag.Bench.Cli.Messages.Keeping;

/// <summary>What the log keeps of the Eye's photos on the person's disk.</summary>
public enum KeepingLogMessage
{
    [Description("A photo, or what was read on it, couldn't be written to the kept photos ({Fault}). I go on.")]
    [Holes(typeof(KeepingFaultHoles))]
    NotWritten,

    [Description("A strip couldn't be written beside the kept photos ({Fault}). The photos themselves are kept.")]
    [Holes(typeof(KeepingFaultHoles))]
    NotBeside,

    [Description("The oldest kept photos couldn't be cleared away ({Fault}). It is tried again in an hour.")]
    [Holes(typeof(KeepingFaultHoles))]
    NotCleared,

    [Description("The event of {EventAtUtc} is over. Nothing keeps {WouldGo} of its {Photos} photos. None was moved.")]
    [Holes(typeof(JudgedEventHoles))]
    EventJudged
}

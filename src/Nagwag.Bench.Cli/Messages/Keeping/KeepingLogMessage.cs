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

    [Description("A strip or a copy with boxes couldn't be written ({Fault}). The photos themselves are kept.")]
    [Holes(typeof(KeepingFaultHoles))]
    NotBeside,

    [Description("The oldest kept photos couldn't be cleared away ({Fault}). It is tried again in an hour.")]
    [Holes(typeof(KeepingFaultHoles))]
    NotCleared,

    [Description("An empty photo couldn't be put away or taken back ({Fault}). It is tried again in an hour.")]
    [Holes(typeof(KeepingFaultHoles))]
    NotPutAway,

    [Description("The event of {EventAtUtc} is over. {Empty} of its {Photos} photos are empty, and go after a day.")]
    [Holes(typeof(JudgedEventHoles))]
    EventJudged
}

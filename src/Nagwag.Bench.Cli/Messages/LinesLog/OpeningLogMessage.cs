using System.ComponentModel;
using LouisAgent.Abstractions.Messages;
using Nagwag.Bench.Cli.Messages.LinesLog.Holes;

namespace Nagwag.Bench.Cli.Messages.LinesLog;

/// <summary>What the log keeps of the Eye at the chat's start, by the contract's own names.</summary>
public enum OpeningLogMessage
{
    [Description("""
        The Eye at the chat's start is in {State}. Not ok: {NotOk}. Can't see: {Unseen}. Pretend: {Pretend}.
        """)]
    [Holes(typeof(EyeAtStartHoles))]
    EyeAtStart,

    [Description("At the chat's start, in full: {Rest}")]
    [Holes(typeof(NotShownHoles))]
    NotShown,

    [Description("none")] NoPart
}

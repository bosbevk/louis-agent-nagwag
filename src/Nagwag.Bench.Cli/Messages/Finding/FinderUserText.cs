using System.ComponentModel;
using LouisAgent.Abstractions.Messages;
using Nagwag.Bench.Cli.Messages.Finding.Holes;

namespace Nagwag.Bench.Cli.Messages.Finding;

/// <summary>What the person reads of the person finder: its row, and a line when it stops and is back.</summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0009-message-text-as-enum-templates.md">the framework's ADR 0009: message text as enum templates</seealso>
public enum FinderUserText
{
    [Description("The person finder isn't working. I'm still watching without it.")]
    NotWorking,

    [Description("The person finder is working again.")]
    WorksAgain,

    [Description("The graphics card stopped. RF-DETR now looks on the processor, with 2 pieces instead of 5.")]
    CardStopped,

    [Description("RF-DETR is back on the graphics card, with 5 pieces.")]
    CardIsBack,

    /// <summary>Only at the start, where the card never looked yet.</summary>
    [Description("RF-DETR can't use the graphics card. It looks on the processor, with 2 pieces instead of 5.")]
    NoCard,

    [Description("RF-DETR")] Row,

    [Description("starting")] Starting,

    [Description("ok")] Ok,

    [Description("not working")] NotOk,

    /// <summary>The row while the chat waits, with its columns where the table that comes after it has them.</summary>
    [Description("  {Name}         {How}")]
    [Holes(typeof(FinderRowHoles))]
    WaitingRow
}

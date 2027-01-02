using System.ComponentModel;
using LouisAgent.Abstractions.Messages;
using Nagwag.Bench.Cli.Messages.Bar.Holes;
using Nagwag.Bench.Cli.Messages.Bar.Holes.Looked;

namespace Nagwag.Bench.Cli.Messages.Bar;

/// <summary>What the line at the bottom of the chat says: what it cost so far, and how its photos fared.</summary>
public enum BarUserText
{
    [Description("Spent: {Amount}")]
    [Holes(typeof(AmountHoles))]
    Spent,

    [Description("Spent: at least {Amount}")]
    [Holes(typeof(AmountHoles))]
    SpentAtLeast,

    [Description("Spent: not counted")] NotCounted,

    [Description("{Spent} · {Photos}")]
    [Holes(typeof(BesideHoles))]
    Beside,

    [Description("Photos: {Taken}, none lost")]
    [Holes(typeof(NoneLostHoles))]
    NoneLost,

    [Description("Photos lost: {Lost} of {Taken}")]
    [Holes(typeof(LostHoles))]
    Lost,

    [Description("{Lost}, {Percent}% success")]
    [Holes(typeof(SuccessHoles))]
    Success,

    [Description("{Lost} ({Reason})")]
    [Holes(typeof(ReasonHoles))]
    Reason,

    [Description("Photos may be missing")] MayBeMissing,

    [Description("{Photos}, {NotLooked} not looked at")]
    [Holes(typeof(NotLookedHoles))]
    NotLooked
}

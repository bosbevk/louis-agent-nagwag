using System.ComponentModel;
using LouisAgent.Abstractions.Messages;
using Nagwag.DocDiagrams.Messages.Holes;

namespace Nagwag.DocDiagrams.Messages;

/// <summary>What the docs' drawing tool says to the person who runs it.</summary>
public enum DocDiagramsUserText
{
    [Description("{Path} written.")]
    [Holes(typeof(WrittenHoles))]
    Written,

    [Description("{Path} is not what its JSON draws: run the tool and commit what it writes.")]
    [Holes(typeof(StaleHoles))]
    Stale,

    [Description("{Path} can't be drawn: {Reason}")]
    [Holes(typeof(UnreadableHoles))]
    Unreadable,

    [Description("No {Solution} in {Start} or any folder above it: run the tool inside Nagwag's repository.")]
    [Holes(typeof(NoSolutionHoles))]
    NoSolution,

    [Description("{Written} written, {Unchanged} unchanged, {Stale} stale, {Failed} that can't be drawn.")]
    [Holes(typeof(SummaryHoles))]
    Summary
}

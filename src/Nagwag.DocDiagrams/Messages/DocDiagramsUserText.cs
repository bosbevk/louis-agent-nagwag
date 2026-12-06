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

    [Description("{Path} can't be drawn: {Reason}")]
    [Holes(typeof(UnreadableHoles))]
    Unreadable,

    [Description("{Written} written, {Unchanged} unchanged, {Failed} that can't be drawn.")]
    [Holes(typeof(SummaryHoles))]
    Summary
}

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

    [Description("--docs needs a folder after it: the folder whose pictures are drawn.")]
    NoDocsValue,

    [Description("{Folder} doesn't exist: give --docs a folder that does.")]
    [Holes(typeof(NoDocsFolderHoles))]
    NoDocsFolder,

    [Description("{Written} written, {Unchanged} unchanged, {Stale} stale, {Failed} that can't be drawn.")]
    [Holes(typeof(SummaryHoles))]
    Summary
}

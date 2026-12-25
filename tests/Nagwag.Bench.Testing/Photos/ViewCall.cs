using LouisAgent.Abstractions.Messages;
using Microsoft.Extensions.AI;
using Nagwag.Bench.Testing.Chat;
using Nagwag.Packs.Watch.Messages.ViewTool;
using Nagwag.Packs.Watch.Messages.ViewTool.Holes;
using Nagwag.Packs.Watch.Photos.Describing;

namespace Nagwag.Bench.Testing.Photos;

/// <summary>The call with which the model has a new photo shown to the person and read by another model.</summary>
public static class ViewCall
{
    /// <summary>What the model, and so the screen, knows the tool by.</summary>
    public const string Tool = nameof(ViewTools.DescribeView);

    /// <summary>
    /// The sentence every reading starts with, and no answer that holds none. It is what the tool's own words are with
    /// nothing filled in, up to the end of their first line.
    /// </summary>
    private static readonly string Opening =
        MessageText.Format(ViewToolMessage.Read, new ReadHoles("", "")).Split('\n')[0].Trim();

    /// <summary>The call as the model writes it. It has no id: the scripted model gives it one.</summary>
    public static FunctionCallContent Written() => new("", Tool);

    /// <summary>
    /// Whether this is the call and a reading came back to it. A photo that wasn't read comes back as an answer too,
    /// one that says so.
    /// </summary>
    public static bool BroughtReading(MadeCall call) =>
        call.Tool == Tool && call.CameBack() && call.Result!.Contains(Opening, StringComparison.Ordinal);
}

using Microsoft.Extensions.AI;
using Nagwag.Packs.Watch.Photos.Describing;

namespace Nagwag.Bench.Testing.Photos;

/// <summary>The call with which the model has a new photo shown to the person and read by another model.</summary>
public static class ViewCall
{
    /// <summary>What the model, and so the screen, knows the tool by.</summary>
    public const string Tool = nameof(ViewTools.DescribeView);

    /// <summary>The call as the model writes it. It has no id: the scripted model gives it one.</summary>
    public static FunctionCallContent Written() => new("", Tool);
}

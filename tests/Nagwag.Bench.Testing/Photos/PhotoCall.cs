using Microsoft.Extensions.AI;
using Nagwag.Packs.Watch.Photos.Showing;

namespace Nagwag.Bench.Testing.Photos;

/// <summary>The call with which the model has a new photo shown to the person.</summary>
public static class PhotoCall
{
    /// <summary>What the model, and so the screen, knows the tool by.</summary>
    public const string Tool = nameof(PhotoTools.ShowPhoto);

    /// <summary>The call as the model writes it. It has no id: the scripted model gives it one.</summary>
    public static FunctionCallContent Written() => new("", Tool);
}

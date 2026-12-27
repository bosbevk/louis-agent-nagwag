using Microsoft.Extensions.AI;
using Nagwag.Packs.Watch.Warmth;

namespace Nagwag.Bench.Testing.Warmth;

/// <summary>The call with which the model asks how warm the Eye is.</summary>
public static class WarmthCall
{
    /// <summary>What the model, and so the screen, knows the tool by.</summary>
    public const string Tool = nameof(WarmthTools.ReadEyeTemperatures);

    /// <summary>The call as the model writes it. It has no id: the scripted model gives it one.</summary>
    public static FunctionCallContent Written() => new("", Tool);
}

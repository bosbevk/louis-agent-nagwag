using Microsoft.Extensions.AI;
using Nagwag.Packs.Watch.Health;

namespace Nagwag.Bench.Testing.Warmth;

/// <summary>The call with which the model asks how the Eye is, how warm it is among it.</summary>
public static class WarmthCall
{
    /// <summary>What the model, and so the screen, knows the tool by.</summary>
    public const string Tool = nameof(HealthTools.ReadEyeHealth);

    /// <summary>The call as the model writes it. It has no id: the scripted model gives it one.</summary>
    public static FunctionCallContent Written() => new("", Tool);
}

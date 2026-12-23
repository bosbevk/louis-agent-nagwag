using LouisAgent.Core.Agent.Toolsets;

namespace Nagwag.Bench.Cli.Messages.Holes;

/// <summary>
/// The framework's own reason why the Eye's tools can't be used, without a full stop at its end. It names our settings
/// and the hash the framework worked out, and holds nothing the Eye wrote.
/// </summary>
public sealed record EyeNotReadyHoles(string Reason)
{
    /// <summary>The reason in this refusal. The framework ends some with a full stop and some without.</summary>
    public static EyeNotReadyHoles Of(ToolsetException refused) => new(refused.Message.TrimEnd('.'));
}

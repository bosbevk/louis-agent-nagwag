using LouisAgent.Core.Config;
using LouisAgent.Core.Config.Choices;
using Microsoft.Extensions.AI;

namespace Nagwag.Bench.Cli.Starting.Sections.Agents;

/// <summary>What a person chose for one of the Eye's agents: the model it runs on, and how hard that thinks.</summary>
public sealed record AgentChoice
{
    /// <summary>The name of the model's profile.</summary>
    public string Profile { get; init; } = "";

    /// <summary>How hard it thinks; none when nobody said, and each part then has its usual way.</summary>
    public ThinkingEffort? Effort { get; init; }

    /// <summary>The same as a request says it; none when nobody said.</summary>
    public ReasoningEffort? FindReasoning() => Effort is { } effort ? ReasoningOf(effort) : null;

    /// <summary>How a request says this much thinking, off too.</summary>
    internal static ReasoningEffort ReasoningOf(ThinkingEffort effort) =>
        new LlmOptions { Thinking = effort }.ResolveThinking() ?? ReasoningEffort.None;
}

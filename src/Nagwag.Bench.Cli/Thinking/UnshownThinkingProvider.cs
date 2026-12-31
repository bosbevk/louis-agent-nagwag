using LouisAgent.Core.Config;
using LouisAgent.Core.Llm.Caching;
using LouisAgent.Core.Llm.Failures;
using LouisAgent.Core.Llm.Providers;
using LouisAgent.Core.Llm.Thinking;
using LouisAgent.Core.Llm.ToolChoice;
using LouisAgent.Core.Llm.ToolSearch;
using LouisAgent.Core.Llm.UsageMapping;
using Microsoft.Extensions.AI;
using Nagwag.Bench.Cli.ModelView;
using Nagwag.Packs.Watch.Reading.Efforts;

namespace Nagwag.Bench.Cli.Thinking;

/// <summary>
/// A model provider whose thinking a person doesn't see: it asks for none of its text and passes none on, so the chat
/// shows the answer alone. No failure says the key, a woken AI's turn thinks as its own setting says, and the model is
/// given the tools and their answers as <see cref="ModelViewClient"/> has them. In all else it is the provider it
/// holds.
/// </summary>
/// <remarks>
/// Decorator (Gang of Four) over the framework's strategy. The framework has no setting that hides a thought it asks
/// for, and it takes a host's provider, so the program names this one.
/// </remarks>
/// <param name="inner">The provider that talks to the model.</param>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0003-provider-strategies.md">the framework's ADR 0003: provider strategies</seealso>
public sealed class UnshownThinkingProvider(ILlmProvider inner) : ILlmProvider
{
    /// <inheritdoc />
    public string Name => inner.Name;

    /// <summary>
    /// How hard the person's own chat thinks, where they set it for the Manager agent; none leaves it to the profile.
    /// </summary>
    public ReasoningEffort? ManagerEffort { get; init; }

    /// <inheritdoc />
    public IChatClient Create(LlmOptions options)
    {
        var client = new ModelViewClient(inner.Create(options), TimeProvider.System);
        // Kept with the client, so what is learned of this model isn't taken for true of another.
        var usual = ManagerEffort is { } effort ? new LeastThinking(effort) : null;
        return new UnshownThinkingClient(new TurnThinkingClient(new UnshownKeyClient(client, options.ApiKey), usual));
    }

    /// <inheritdoc />
    public IUsageMapper CreateUsageMapper() => inner.CreateUsageMapper();

    /// <inheritdoc />
    public IPromptCachingStrategy CreatePromptCaching(LlmOptions options) => inner.CreatePromptCaching(options);

    /// <inheritdoc />
    public IStaleThinking CreateStaleThinking(LlmOptions options) =>
        new UnshownStaleThinking(inner.CreateStaleThinking(options));

    /// <inheritdoc />
    public IOwedToolChoice CreateOwedToolChoice(LlmOptions options) => inner.CreateOwedToolChoice(options);

    /// <inheritdoc />
    public IToolSearch CreateToolSearch(LlmOptions options) => inner.CreateToolSearch(options);

    /// <inheritdoc />
    public IModelFailures CreateFailures(LlmOptions options) => inner.CreateFailures(options);
}

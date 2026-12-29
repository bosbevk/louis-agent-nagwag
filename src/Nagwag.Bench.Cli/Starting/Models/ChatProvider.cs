using LouisAgent.Core.Anthropic;
using LouisAgent.Core.Llm.Providers;
using LouisAgent.Core.Ollama;
using LouisAgent.Core.OpenAi;

namespace Nagwag.Bench.Cli.Starting.Models;

/// <summary>
/// A provider the chat can talk to, and what the start has to know of it. A profile's <c>Provider</c> picks one by
/// its name once, and the code asks that one from then on.
/// </summary>
/// <param name="Provider">The framework's own way of talking to it.</param>
/// <param name="NeedsKey">Whether a model at this address is asked under a key.</param>
/// <param name="NeedsAddress">Whether it has no address of its own, so the profile must give one.</param>
/// <param name="PassesOnToItsCloud">Whether one on a person's own computer can pass a model on to its cloud.</param>
/// <param name="LoadsOnAnEmptyRequest">
/// Whether its server loads a model on a request that holds no message, and then makes no answer.
/// </param>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0003-provider-strategies.md">the framework's ADR 0003: provider strategies</seealso>
internal sealed record ChatProvider(ILlmProvider Provider, Func<Uri?, bool> NeedsKey, bool NeedsAddress = false,
    bool PassesOnToItsCloud = false, bool LoadsOnAnEmptyRequest = false)
{
    /// <summary>The host of Ollama's cloud.</summary>
    public const string OllamasCloud = "ollama.com";

    /// <summary>Every provider the program has, as louis-agent.dev names them.</summary>
    public static IReadOnlyList<ChatProvider> All { get; } =
    [
        new(AnthropicProvider.Instance, _ => true),
        new(OllamaProvider.Instance, address => address?.Host == OllamasCloud, PassesOnToItsCloud: true,
            LoadsOnAnEmptyRequest: true),
        new(OpenAiCompatibleProvider.Instance, _ => false, NeedsAddress: true)
    ];

    /// <summary>The names of them all, as a person reads them.</summary>
    public static string Names => string.Join(", ", All.Select(one => one.Provider.Name));

    /// <summary>The one of this name, or none when the program has no such provider.</summary>
    public static ChatProvider? Of(string name) =>
        All.FirstOrDefault(one => one.Provider.Name.Equals(name, StringComparison.OrdinalIgnoreCase));
}

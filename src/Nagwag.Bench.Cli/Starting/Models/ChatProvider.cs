using LouisAgent.Core.Anthropic;
using LouisAgent.Core.Llm.Providers;
using LouisAgent.Core.Ollama;
using LouisAgent.Core.OpenAi;
using Nagwag.Bench.Cli.Spotting;

namespace Nagwag.Bench.Cli.Starting.Models;

/// <summary>
/// A provider a profile may name, and what the start has to know of it: whether it can talk, and what it needs. A
/// profile's <c>Provider</c> picks one by its name once, and the code asks that one from then on.
/// </summary>
/// <param name="Name">What a profile calls it.</param>
/// <param name="Talks">
/// The framework's own way of talking to it. None for the spotter, which finds people in photos and says no word, and
/// which the program makes only when it is switched on.
/// </param>
/// <param name="NeedsKey">Whether a model at this address is asked under a key.</param>
/// <param name="NeedsAddress">Whether it has no address of its own, so the profile must give one.</param>
/// <param name="PassesOnToItsCloud">Whether one on a person's own computer can pass a model on to its cloud.</param>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0003-provider-strategies.md">the framework's ADR 0003: provider strategies</seealso>
internal sealed record ChatProvider(string Name, ILlmProvider? Talks, Func<Uri?, bool> NeedsKey,
    bool NeedsAddress = false, bool PassesOnToItsCloud = false)
{
    /// <summary>The host of Ollama's cloud.</summary>
    public const string OllamasCloud = "ollama.com";

    /// <summary>Every provider the program has, as louis-agent.dev names them.</summary>
    public static IReadOnlyList<ChatProvider> All { get; } =
    [
        Talking(AnthropicProvider.Instance, _ => true),
        Talking(OllamaProvider.Instance, address => address?.Host == OllamasCloud) with { PassesOnToItsCloud = true },
        Talking(OpenAiCompatibleProvider.Instance, _ => false) with { NeedsAddress = true },
        new(SpotterProvider.ProviderName, Talks: null, _ => false)
    ];

    /// <summary>The names of those that can talk, as a person reads them.</summary>
    public static string Names => string.Join(", ", All.Where(one => one.CanChat).Select(one => one.Name));

    /// <summary>Whether a person, or an AI that looks, can have it as its model.</summary>
    public bool CanChat => Talks is not null;

    /// <summary>The one of this name, or none when the program has no such provider.</summary>
    public static ChatProvider? Of(string name) =>
        All.FirstOrDefault(one => one.Name.Equals(name, StringComparison.OrdinalIgnoreCase));

    /// <summary>One the framework can talk to, under its own name.</summary>
    private static ChatProvider Talking(ILlmProvider provider, Func<Uri?, bool> needsKey) =>
        new(provider.Name, provider, needsKey);
}

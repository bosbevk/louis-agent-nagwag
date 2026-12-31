using System.Collections.Concurrent;
using System.Net;
using System.Text;
using LouisAgent.Core.Config;
using LouisAgent.Core.Llm.Caching;
using LouisAgent.Core.Llm.Failures;
using LouisAgent.Core.Llm.Providers;
using LouisAgent.Core.Llm.Thinking;
using LouisAgent.Core.Llm.ToolChoice;
using LouisAgent.Core.Llm.ToolSearch;
using LouisAgent.Core.Llm.UsageMapping;
using LouisAgent.Core.Ollama;
using Microsoft.Extensions.AI;
using OllamaSharp;

namespace Nagwag.Bench.Cli.Tests.Warming;

/// <summary>
/// The framework's way of talking to Ollama, with the server played in the process: it answers an empty request as
/// Ollama does, the model loaded and nothing said, and keeps what it was sent. Nothing goes over the network.
/// </summary>
/// <seealso href="https://docs.ollama.com/faq">Ollama: preload a model with an empty request, and keep_alive</seealso>
internal sealed class StubbedOllama : HttpMessageHandler, ILlmProvider, IModelFailures
{
    private readonly ConcurrentQueue<(string Path, string Body)> _asked = new();

    /// <summary>The model it says it loaded.</summary>
    public string Model { get; init; } = "qwen3:4b-instruct-2507-q4_K_M";

    private string Loaded => $$"""
        {"model":"{{Model}}","created_at":"2026-01-01T00:00:00Z",
        "message":{"role":"assistant","content":""},"done":true,"done_reason":"load"}
        """;

    /// <summary>
    /// Whether it answers that it is too busy, and names that a busy moment, as a paid provider does, which the
    /// framework would ask again for.
    /// </summary>
    public bool IsBusy { get; init; }

    /// <summary>Each request: where it was sent and what it held.</summary>
    public IReadOnlyList<(string Path, string Body)> Asked => [.. _asked];

    public string Name => OllamaProvider.Instance.Name;

    public IChatClient Create(LlmOptions options)
    {
        var http = new HttpClient(this, disposeHandler: false) { BaseAddress = new Uri("http://ollama.invalid") };
        return new ExplicitThinkingChatClient(new OllamaApiClient(http, options.Model));
    }

    public IUsageMapper CreateUsageMapper() => ((ILlmProvider)OllamaProvider.Instance).CreateUsageMapper();

    public IPromptCachingStrategy CreatePromptCaching(LlmOptions options) =>
        ((ILlmProvider)OllamaProvider.Instance).CreatePromptCaching(options);

    public IStaleThinking CreateStaleThinking(LlmOptions options) =>
        ((ILlmProvider)OllamaProvider.Instance).CreateStaleThinking(options);

    public IOwedToolChoice CreateOwedToolChoice(LlmOptions options) =>
        ((ILlmProvider)OllamaProvider.Instance).CreateOwedToolChoice(options);

    public IToolSearch CreateToolSearch(LlmOptions options) =>
        ((ILlmProvider)OllamaProvider.Instance).CreateToolSearch(options);

    public IModelFailures CreateFailures(LlmOptions options) => this;

    public ModelFailure Of(Exception failure) => ModelFailure.Transient;

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        var body = await request.Content!.ReadAsStringAsync(cancellationToken);
        _asked.Enqueue((request.RequestUri!.AbsolutePath, body));
        return new HttpResponseMessage(IsBusy ? HttpStatusCode.ServiceUnavailable : HttpStatusCode.OK)
        {
            Content = new StringContent(Loaded.ReplaceLineEndings(""), Encoding.UTF8, "application/json")
        };
    }
}

using System.Runtime.CompilerServices;
using Anthropic.Models.Messages;
using LouisAgent.Core.Anthropic;
using LouisAgent.Core.Config;
using LouisAgent.Core.Llm.Providers;
using Microsoft.Extensions.AI;
using Nagwag.Bench.Cli.Thinking;
using ChatMessage = Microsoft.Extensions.AI.ChatMessage;

namespace Nagwag.Bench.Cli.Tests.Thinking;

/// <summary>
/// A provider that leaves the thinking's text out asks its model to think as before, and is the inner provider in
/// all else.
/// </summary>
public sealed class UnshownThinkingTests
{
    private static readonly LlmOptions Model = new() { Model = "claude-haiku-5-5" };

    /// <summary>The interface's members have default bodies, so one not passed on would go unnoticed.</summary>
    [Test]
    public void EveryMemberOfAProvider_IsItsOwn()
    {
        var map = typeof(UnshownThinkingProvider).GetInterfaceMap(typeof(ILlmProvider));

        Assert.That(map.TargetMethods.Where(method => method.DeclaringType != typeof(UnshownThinkingProvider))
            .Select(method => method.Name), Is.Empty);
    }

    /// <summary>What the inner provider answers is what is answered.</summary>
    [Test]
    public void WhatTheInnerProviderSays_IsSaid()
    {
        ILlmProvider inner = AnthropicProvider.Instance;
        ILlmProvider unshown = new UnshownThinkingProvider(inner);

        Assert.Multiple(() =>
        {
            Assert.That(unshown.Name, Is.EqualTo(inner.Name));
            Assert.That(unshown.CreateUsageMapper(), Is.TypeOf(inner.CreateUsageMapper().GetType()));
            Assert.That(unshown.CreatePromptCaching(Model), Is.TypeOf(inner.CreatePromptCaching(Model).GetType()));
            Assert.That(unshown.CreateOwedToolChoice(Model),
                Is.TypeOf(inner.CreateOwedToolChoice(Model).GetType()));
            Assert.That(unshown.CreateToolSearch(Model), Is.TypeOf(inner.CreateToolSearch(Model).GetType()));
            Assert.That(unshown.CreateFailures(Model), Is.TypeOf(inner.CreateFailures(Model).GetType()));
        });
    }

    /// <summary>
    /// The request goes with a copy that asks for no text at the same effort, and what was given stays as it was.
    /// </summary>
    [Test]
    public async Task ARequest_AsksForNoText_AndTheGivenOptionsStay([Values] bool streams)
    {
        var sent = new Keeping();
        using var client = new UnshownThinkingClient(sent);
        var given = Asking();

        if (streams) await client.GetStreamingResponseAsync([], given).ToListAsync();
        else await client.GetResponseAsync([], given);

        Assert.Multiple(() =>
        {
            Assert.That(sent.Options!.Reasoning!.Output, Is.EqualTo(ReasoningOutput.None));
            Assert.That(sent.Options.Reasoning.Effort, Is.EqualTo(ReasoningEffort.Medium));
            Assert.That(given.Reasoning!.Output, Is.EqualTo(ReasoningOutput.Full));
        });
    }

    /// <summary>
    /// A chat resumed on moved tools writes its thinking setting itself, ahead of the client, and it too asks for no
    /// text.
    /// </summary>
    [Test]
    public void AResumedChatsRequest_AsksForNoText()
    {
        var stale = new UnshownThinkingProvider(AnthropicProvider.Instance).CreateStaleThinking(Model);
        var given = Asking();

        var prepared = stale.Prepare(given);

        var written = (MessageCreateParams)prepared.RawRepresentationFactory!(null!)!;
        Assert.Multiple(() =>
        {
            Assert.That(written.RawBodyData["thinking"].GetRawText(), Does.Contain("\"display\":\"omitted\""));
            Assert.That(given.Reasoning!.Output, Is.EqualTo(ReasoningOutput.Full));
        });
    }

    /// <summary>Options as the framework writes them: medium effort, all of the thinking.</summary>
    private static ChatOptions Asking() =>
        new() { Reasoning = new ReasoningOptions { Effort = ReasoningEffort.Medium, Output = ReasoningOutput.Full } };

    /// <summary>A client that keeps the options it was sent.</summary>
    private sealed class Keeping : IChatClient
    {
        public ChatOptions? Options { get; private set; }

        public Task<ChatResponse> GetResponseAsync(IEnumerable<ChatMessage> messages, ChatOptions? options = null,
            CancellationToken cancellationToken = default)
        {
            Options = options;
            return Task.FromResult(new ChatResponse());
        }

        public async IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(IEnumerable<ChatMessage> messages,
            ChatOptions? options = null, [EnumeratorCancellation] CancellationToken cancellationToken = default)
        {
            Options = options;
            await Task.Yield();
            yield break;
        }

        public object? GetService(System.Type serviceType, object? serviceKey = null) => null;

        public void Dispose()
        {
        }
    }
}

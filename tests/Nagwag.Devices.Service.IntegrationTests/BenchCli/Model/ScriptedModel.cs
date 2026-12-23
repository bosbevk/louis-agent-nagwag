using System.Runtime.CompilerServices;
using Microsoft.Extensions.AI;

namespace Nagwag.Devices.Service.IntegrationTests.BenchCli.Model;

/// <summary>
/// A model that thinks nothing: each time it is asked it gives the next reply the test wrote for it, and once those are
/// used up it says it is done. It keeps the tools it was offered and the last result it read.
/// </summary>
internal sealed class ScriptedModel : IChatClient
{
    private readonly Queue<IReadOnlyList<AIContent>> _replies = [];

    /// <summary>The names of the tools the last request offered it.</summary>
    public IReadOnlyList<string> Offered { get; private set; } = [];

    /// <summary>What a call last came back with, as the model read it; empty while nothing has.</summary>
    public string LastRead { get; private set; } = "";

    /// <summary>Adds a reply to its script, one that makes these calls together.</summary>
    public void AddReply(params IEnumerable<FunctionCallContent> calls) => _replies.Enqueue([.. calls]);

    /// <summary>Forgets the last result, so an old one is never taken for a new one.</summary>
    public void ForgetLastRead() => LastRead = "";

    /// <inheritdoc />
    public Task<ChatResponse> GetResponseAsync(IEnumerable<ChatMessage> messages, ChatOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        Offered = [.. (options?.Tools ?? []).Select(tool => tool.Name)];

        var result = messages.Last().Contents.OfType<FunctionResultContent>().LastOrDefault();
        LastRead = result?.Result?.ToString() ?? LastRead;

        var said = _replies.TryDequeue(out var next) ? next : [new TextContent("Done.")];
        var reply = new ChatMessage(ChatRole.Assistant, [.. said]);
        return Task.FromResult(new ChatResponse(reply));
    }

    /// <inheritdoc />
    public async IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(IEnumerable<ChatMessage> messages,
        ChatOptions? options = null, [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        var response = await GetResponseAsync(messages, options, cancellationToken);
        foreach (var update in response.ToChatResponseUpdates())
            yield return update;
    }

    /// <inheritdoc />
    public object? GetService(Type serviceType, object? serviceKey = null) => null;

    /// <summary>It holds nothing to let go.</summary>
    public void Dispose()
    {
    }
}

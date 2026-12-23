using System.Runtime.CompilerServices;
using Microsoft.Extensions.AI;

namespace Nagwag.Devices.Service.IntegrationTests.BenchCli.Model;

/// <summary>
/// A model that thinks nothing: asked something, it makes the one call the test told it to, and once it has read what
/// came back it says it is done. It keeps the tools it was offered and the last result it read.
/// </summary>
internal sealed class ScriptedModel : IChatClient
{
    private FunctionCallContent? _nextCall;

    /// <summary>The names of the tools the last request offered it.</summary>
    public IReadOnlyList<string> Offered { get; private set; } = [];

    /// <summary>What its last call came back with, as the model read it; empty while nothing has.</summary>
    public string LastRead { get; private set; } = "";

    /// <summary>Has it call this tool at the next question, with nothing read of that call yet.</summary>
    public void CallNext(string tool, Dictionary<string, object?>? arguments)
    {
        _nextCall = new FunctionCallContent(Guid.NewGuid().ToString("N"), tool, arguments);
        LastRead = "";
    }

    /// <inheritdoc />
    public Task<ChatResponse> GetResponseAsync(IEnumerable<ChatMessage> messages, ChatOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        Offered = [.. (options?.Tools ?? []).Select(tool => tool.Name)];

        // A result to read means the call was made, so it answers; anything else is a new question, so it calls.
        var result = messages.Last().Contents.OfType<FunctionResultContent>().LastOrDefault();
        LastRead = result?.Result?.ToString() ?? LastRead;
        AIContent said = result is null && _nextCall is { } call ? call : new TextContent("Done.");

        var reply = new ChatMessage(ChatRole.Assistant, [said]);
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

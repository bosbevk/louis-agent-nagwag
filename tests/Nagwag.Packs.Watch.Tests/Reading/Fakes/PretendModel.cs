using Microsoft.Extensions.AI;

namespace Nagwag.Packs.Watch.Tests.Reading.Fakes;

/// <summary>
/// A model that thinks nothing: it answers what the test gives it, each time it is asked, and keeps every request. No
/// real model is ever reached.
/// </summary>
internal sealed class PretendModel(Func<CancellationToken, Task<ChatResponse>> answer) : IChatClient
{
    private readonly List<KeptAsk> _asks = [];

    /// <summary>Every request it was sent, in order.</summary>
    public IReadOnlyList<KeptAsk> Asks
    {
        get
        {
            lock (_asks) return [.. _asks];
        }
    }

    /// <summary>A model that says these words, and may give a reason why it ended there.</summary>
    public static PretendModel Saying(string words, ChatFinishReason? because = null) => new(_ =>
    {
        var said = new ChatMessage(ChatRole.Assistant, words);
        return Task.FromResult(new ChatResponse(said) { FinishReason = because });
    });

    /// <summary>A model that takes no notice of a stop and never answers.</summary>
    public static PretendModel Silent()
    {
        var never = new TaskCompletionSource<ChatResponse>();
        return new PretendModel(_ => never.Task);
    }

    /// <summary>A model that fails with this as soon as it is asked.</summary>
    public static PretendModel Failing(Exception failure) => new(_ => Task.FromException<ChatResponse>(failure));

    /// <inheritdoc />
    public Task<ChatResponse> GetResponseAsync(IEnumerable<ChatMessage> messages, ChatOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        var ask = new KeptAsk([.. messages], options, cancellationToken);
        lock (_asks) _asks.Add(ask);
        return Counts is { } count && ask.IsACount ? count() : answer(cancellationToken);
    }

    /// <summary>
    /// What it answers when it is asked only who is in one photo; left out, the same as to any other request.
    /// </summary>
    public Func<Task<ChatResponse>>? Counts { get; init; }

    /// <summary>The reader never asks for an answer in pieces.</summary>
    public IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(IEnumerable<ChatMessage> messages,
        ChatOptions? options = null, CancellationToken cancellationToken = default) =>
        throw new NotSupportedException();

    /// <inheritdoc />
    public object? GetService(Type serviceType, object? serviceKey = null) => null;

    /// <summary>It holds nothing to let go.</summary>
    public void Dispose()
    {
    }
}

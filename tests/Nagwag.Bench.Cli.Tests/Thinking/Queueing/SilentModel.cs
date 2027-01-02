using System.Runtime.CompilerServices;
using Microsoft.Extensions.AI;

namespace Nagwag.Bench.Cli.Tests.Thinking.Queueing;

/// <summary>A model that never answers, and says when it was first asked and how many questions it has.</summary>
internal sealed class SilentModel : IChatClient
{
    private readonly TaskCompletionSource<CancellationToken> _asked =
        new(TaskCreationOptions.RunContinuationsAsynchronously);

    private int _count;

    /// <summary>Done once it is asked, with the stop that question came with.</summary>
    public Task<CancellationToken> Asked => _asked.Task;

    /// <summary>How many questions reached it.</summary>
    public int Count => Volatile.Read(ref _count);

    /// <inheritdoc />
    public async Task<ChatResponse> GetResponseAsync(IEnumerable<ChatMessage> messages, ChatOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        Interlocked.Increment(ref _count);
        _asked.TrySetResult(cancellationToken);
        await Task.Delay(Timeout.Infinite, cancellationToken);
        return new ChatResponse();
    }

    /// <inheritdoc />
    public async IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(IEnumerable<ChatMessage> messages,
        ChatOptions? options = null, [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        await GetResponseAsync(messages, options, cancellationToken);
        yield break;
    }

    /// <inheritdoc />
    public object? GetService(Type serviceType, object? serviceKey = null) => null;

    /// <inheritdoc />
    public void Dispose()
    {
    }
}

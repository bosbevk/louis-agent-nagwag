using System.ClientModel;
using System.Net;
using System.Runtime.CompilerServices;
using Anthropic.Exceptions;
using Microsoft.Extensions.AI;

namespace Nagwag.Bench.Cli.Thinking;

/// <summary>
/// A model's client whose failures never say the key: one that holds it is passed on as its words and its status alone,
/// with the key hidden. Any other failure is passed on as it came, since the framework tells by its kind what to do.
/// </summary>
/// <remarks>Decorator (Gang of Four), as <see cref="DelegatingChatClient"/> is made for.</remarks>
/// <param name="inner">The client that talks to the model.</param>
/// <param name="key">The key it asks under, or none.</param>
internal sealed class UnshownKeyClient(IChatClient inner, string? key) : DelegatingChatClient(inner)
{
    /// <summary>What stands in the key's place.</summary>
    private const string Hidden = "***";

    /// <inheritdoc />
    public override async Task<ChatResponse> GetResponseAsync(IEnumerable<ChatMessage> messages,
        ChatOptions? options = null, CancellationToken cancellationToken = default)
    {
        try
        {
            return await base.GetResponseAsync(messages, options, cancellationToken);
        }
        catch (Exception failure) when (HoldsTheKey(failure))
        {
            throw WithoutTheKey(failure);
        }
    }

    /// <inheritdoc />
    public override async IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(
        IEnumerable<ChatMessage> messages, ChatOptions? options = null,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        await using var updates = base.GetStreamingResponseAsync(messages, options, cancellationToken)
            .GetAsyncEnumerator(cancellationToken);
        while (await HasMoreAsync(updates)) yield return updates.Current;
    }

    /// <summary>Whether another piece came. A yield can't sit in a try with a catch, so it is asked for here.</summary>
    private async Task<bool> HasMoreAsync(IAsyncEnumerator<ChatResponseUpdate> updates)
    {
        try
        {
            return await updates.MoveNextAsync();
        }
        catch (Exception failure) when (HoldsTheKey(failure))
        {
            throw WithoutTheKey(failure);
        }
    }

    /// <summary>Whether the key stands anywhere in this failure, the ones inside it too.</summary>
    private bool HoldsTheKey(Exception failure) =>
        !string.IsNullOrWhiteSpace(key) && failure.ToString().Contains(key, StringComparison.Ordinal);

    /// <summary>
    /// A failure with the words of this one and the status the server answered with, so a refusal is still told from
    /// a server nobody reached, and nothing else of it.
    /// </summary>
    private Exception WithoutTheKey(Exception failure)
    {
        var words = failure.Message.Replace(key!, Hidden, StringComparison.Ordinal);
        return StatusOf(failure) is { } status
            ? new HttpRequestException(words, inner: null, status)
            : new InvalidOperationException(words);
    }

    /// <summary>The status the server answered with, whichever provider's error this is; none without one.</summary>
    private static HttpStatusCode? StatusOf(Exception failure) => failure switch
    {
        AnthropicApiException refused => refused.StatusCode,
        ClientResultException { Status: > 0 } refused => (HttpStatusCode)refused.Status,
        HttpRequestException refused => refused.StatusCode,
        _ => null
    };
}

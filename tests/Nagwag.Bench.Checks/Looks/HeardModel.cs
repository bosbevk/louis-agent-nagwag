using Microsoft.Extensions.AI;

namespace Nagwag.Bench.Checks.Looks;

/// <summary>
/// A model that remembers what came of its last request. The reader says only in its own words that one failed, and a
/// run has to know whether the next would fail too.
/// </summary>
internal sealed class HeardModel(IChatClient model) : DelegatingChatClient(model)
{
    /// <summary>The tokens of the last answer; none when the provider told none.</summary>
    public UsageDetails? Tokens { get; private set; }

    /// <summary>What broke the last request; none when it was answered or ran out of time.</summary>
    public Exception? Broken { get; private set; }

    /// <inheritdoc />
    public override async Task<ChatResponse> GetResponseAsync(IEnumerable<ChatMessage> messages,
        ChatOptions? options = null, CancellationToken cancellationToken = default)
    {
        (Tokens, Broken) = (null, null);
        try
        {
            var answer = await base.GetResponseAsync(messages, options, cancellationToken);
            Tokens = answer.Usage;
            return answer;
        }
        catch (Exception broken) when (broken is not OperationCanceledException)
        {
            Broken = broken;
            throw;
        }
    }
}

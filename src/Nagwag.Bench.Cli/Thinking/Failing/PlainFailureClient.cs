using System.Runtime.CompilerServices;
using LouisAgent.Abstractions.Logging;
using LouisAgent.Abstractions.Messages;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Logging;
using Nagwag.Bench.Cli.Messages;
using Nagwag.Bench.Cli.Messages.Holes.ModelView;
using Nagwag.Bench.Cli.Messages.ModelView;
using Nagwag.Bench.Cli.ModelView.Claims;
using Nagwag.Packs.Watch.Reading.Failures;

namespace Nagwag.Bench.Cli.Thinking.Failing;

/// <summary>
/// A model's client that answers a person in the chat with one plain sentence when the model can't be reached, and
/// leaves the technical reason to the log. Any other request fails as it did.
/// </summary>
/// <remarks>
/// Decorator (Gang of Four), as <see cref="DelegatingChatClient"/> is made for. The framework writes a failure's own
/// words in the chat and has no setting for them, so the failure ends here, as an answer.
/// </remarks>
/// <param name="inner">The client that talks to the model.</param>
/// <param name="patient">The same one, which asks again after a busy moment.</param>
/// <param name="model">The model's name.</param>
/// <param name="isWatching">Whether the program looks after what moves as things are now.</param>
/// <param name="findLog">Finds the log once there is something to say.</param>
/// <param name="whenUnreached">Hears each time that sentence is said.</param>
internal sealed class PlainFailureClient(IChatClient inner, IChatClient patient, string? model, Func<bool> isWatching,
    Func<ILogger> findLog, Action whenUnreached) : DelegatingChatClient(inner)
{
    /// <inheritdoc />
    public override async IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(
        IEnumerable<ChatMessage> messages, ChatOptions? options = null,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        if (!ChatTurn.IsOfChat(options))
        {
            await foreach (var update in base.GetStreamingResponseAsync(messages, options, cancellationToken))
                yield return update;
            yield break;
        }

        // Asked again in here, since the framework can't ask again what ended as an answer.
        await using var updates = patient.GetStreamingResponseAsync(messages, options, cancellationToken)
            .GetAsyncEnumerator(cancellationToken);
        var (hasSpoken, hasCalled) = (false, false);
        while (true)
        {
            var (hasMore, failure) = await MoveOnAsync(updates, hasCalled, cancellationToken);
            if (failure is not null) yield return Tell(failure, hasSpoken);
            if (!hasMore) yield break;

            hasSpoken |= updates.Current.Text.Length > 0;
            hasCalled |= updates.Current.Contents.OfType<FunctionCallContent>().Any();
            yield return updates.Current;
        }
    }

    /// <summary>Whether another piece came, or the failure the person is to read of.</summary>
    private static async Task<(bool HasMore, Exception? Failure)> MoveOnAsync(
        IAsyncEnumerator<ChatResponseUpdate> updates, bool hasCalled, CancellationToken stop)
    {
        try
        {
            return (await updates.MoveNextAsync(), null);
        }
        // After a call it still fails, or the framework would run that call as if the answer were whole.
        catch (Exception failure) when (!hasCalled && !stop.IsCancellationRequested && !IsAboutMoney(failure))
        {
            return (false, failure);
        }
    }

    /// <summary>Whether money ran out, which the framework tells in words of its own.</summary>
    private static bool IsAboutMoney(Exception failure) =>
        ModelRefusals.Of(failure) is ModelRefusal.CreditUsedUp or ModelRefusal.BudgetReached;

    private ChatResponseUpdate Tell(Exception failure, bool hasSpoken)
    {
        // The kinds alone: a provider's own words could repeat what it was sent.
        List<string> faults = [];
        for (var one = failure; one is not null; one = one.InnerException) faults.Add(one.GetType().Name);
        var fault = new NoAnswerHoles(string.Join(", ", faults));
        // No warning, since the chat shows those.
        findLog().Log(LogLevel.Information, ModelLogMessage.NoAnswer, fault);
        if (RefusalReason.Of(failure) is { Length: > 0 } reason)
            findLog().Log(LogLevel.Information, ModelLogMessage.Refused, new RefusedHoles(reason));
        whenUnreached();

        var told = (ModelRefusals.Of(failure), isWatching()) switch
        {
            (ModelRefusal.TooLong, _) => NowText.TooLong,
            (_, true) => NowText.NotReachedWatching,
            _ => NowText.NotReached
        };
        // The framework looks for a price by this name, and warns in the chat when there is none.
        return new ChatResponseUpdate(ChatRole.Assistant, $"{(hasSpoken ? "\n\n" : "")}{MessageText.Format(told)}")
        { ModelId = model };
    }
}

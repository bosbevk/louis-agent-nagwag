using System.Net;
using Anthropic.Exceptions;
using LouisAgent.Abstractions.Messages;
using LouisAgent.Core.Agent.Toolsets;
using LouisAgent.Core.Llm.Replay;
using LouisAgent.Core.Pricing.Rates;
using LouisAgent.Core.Usage.Budgets;
using LouisAgent.Evals.Grading;
using Nagwag.Bench.Checks.Messages;
using Nagwag.Bench.Checks.Messages.Holes.Replays;
using Nagwag.Bench.Checks.Messages.Holes.Stops;
using Nagwag.Bench.Checks.Pretend;
using NUnit.Framework;

namespace Nagwag.Bench.Checks.Evals.Stops;

/// <summary>
/// Says in plain words why a run stopped before everything was measured, and what to do about it. What the model's side
/// wrote is never among them, since an answer from outside can repeat the key it was sent.
/// </summary>
public static class StopReason
{
    /// <summary>
    /// The words for this failure, in a run that asks this model within this limit, a cost shown in this currency.
    /// Once a person has asked for a stop, that is why, whatever broke because of it.
    /// </summary>
    public static string Of(Exception broken, string? model, DisplayCurrency? shownIn, SpendingLimit limit,
        CancellationToken stopping) =>
        broken switch
        {
            _ when stopping.IsCancellationRequested => MessageText.Format(ChecksUserText.StoppedByHand),
            // The framework's judge wraps what broke its model, and says it again in words that can't be shown.
            JudgeFailedException { InnerException: { } beneath } => Of(beneath, model, shownIn, limit, stopping),
            BudgetReachedException when !limit.KnowsTheCost => TellPriceUnknown(model),
            BudgetReachedException => TellLimitReached(limit, shownIn),
            ToolsetException unusable => TellToolsNotReady(unusable),
            ModelReplayMissException outgrown => TellOutgrown(outgrown),
            // Both are written for a person already: the port is taken, or what answers there isn't pretend.
            AssertionException or NotPretendException => broken.Message,
            // A request that ran out of time is a TaskCanceledException, so this one is a person's own.
            OperationCanceledException and not TaskCanceledException =>
                MessageText.Format(ChecksUserText.StoppedByHand),
            _ => TellBroken(broken)
        };

    /// <summary>A request to this model had no known price.</summary>
    private static string TellPriceUnknown(string? model)
    {
        var unpriced = new PriceUnknownHoles(model);
        return MessageText.Format(ChecksUserText.PriceUnknown, unpriced);
    }

    /// <summary>The limit is spent.</summary>
    private static string TellLimitReached(SpendingLimit limit, DisplayCurrency? shownIn)
    {
        var reached = new LimitReachedHoles(limit.Describe(shownIn));
        return MessageText.Format(ChecksUserText.LimitReached, reached);
    }

    /// <summary>The Eye's tools aren't the ones a person accepted.</summary>
    private static string TellToolsNotReady(ToolsetException unusable)
    {
        var reason = new ToolsNotReadyHoles(unusable.Message);
        return MessageText.Format(ChecksUserText.ToolsNotReady, reason);
    }

    /// <summary>The recording has no answer to what the agent asks now.</summary>
    private static string TellOutgrown(ModelReplayMissException outgrown)
    {
        // The framework names the part of the request that is different, and never what it says.
        var difference = new RecordingOutgrownHoles(outgrown.Message);
        return MessageText.Format(ChecksUserText.RecordingOutgrown, difference);
    }

    /// <summary>
    /// Anything else: a model the network never got a request to, one that answered with a refusal, or a fault of
    /// another kind.
    /// </summary>
    private static string TellBroken(Exception broken) => FindRequest(broken) switch
    {
        AnthropicApiException refused => TellRefused(broken, refused.StatusCode),
        HttpRequestException { StatusCode: { } status } => TellRefused(broken, status),
        HttpRequestException unreached => TellNotReached(unreached),
        _ => TellBrokeOff(broken.GetType().Name)
    };

    /// <summary>The failed request beneath this failure, if there is one, as the SDK or .NET tells it.</summary>
    private static Exception? FindRequest(Exception? broken)
    {
        while (broken is not (null or AnthropicApiException or HttpRequestException))
            broken = broken.InnerException;
        return broken;
    }

    /// <summary>The model's side answered, and it was a refusal with this status.</summary>
    private static string TellRefused(Exception broken, HttpStatusCode status) =>
        TellBrokeOff($"{broken.GetType().Name}, HTTP status {(int)status}");

    /// <summary>The network never got a request to the model.</summary>
    private static string TellNotReached(HttpRequestException unreached)
    {
        var failure = new ModelNotReachedHoles(unreached.HttpRequestError);
        return MessageText.Format(ChecksUserText.ModelNotReached, failure);
    }

    /// <summary>It broke off, by the kind of failure it was.</summary>
    private static string TellBrokeOff(string failure)
    {
        var brokeOff = new PlayBrokeOffHoles(failure);
        return MessageText.Format(ChecksUserText.PlayBrokeOff, brokeOff);
    }
}

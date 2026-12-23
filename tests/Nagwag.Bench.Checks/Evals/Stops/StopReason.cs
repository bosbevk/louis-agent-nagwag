using LouisAgent.Abstractions.Messages;
using LouisAgent.Core.Agent.Toolsets;
using LouisAgent.Core.Usage.Budgets;
using Nagwag.Bench.Checks.Evals.Records;
using Nagwag.Bench.Checks.Messages;
using Nagwag.Bench.Checks.Messages.Holes.Stops;
using NUnit.Framework;

namespace Nagwag.Bench.Checks.Evals.Stops;

/// <summary>Says in plain words why a run stopped before every play was measured, and what to do about it.</summary>
public static class StopReason
{
    /// <summary>The words for this failure, in this run with this limit.</summary>
    public static string Of(Exception broken, EvalRunRecord run, SpendingLimit limit) => broken switch
    {
        BudgetReachedException when !limit.KnowsTheCost => TellPriceUnknown(run),
        BudgetReachedException => TellLimitReached(run),
        ToolsetException unusable => TellToolsNotReady(unusable),
        // Both are written for a person already: the port is taken, or what answers there isn't pretend.
        AssertionException or NotPretendException => broken.Message,
        // A request that ran out of time is a TaskCanceledException, so this one is a person's own.
        OperationCanceledException and not TaskCanceledException => MessageText.Format(ChecksUserText.StoppedByHand),
        _ when FindUnreached(broken) is { } unreached => TellNotReached(unreached),
        _ => TellBrokeOff(broken)
    };

    /// <summary>
    /// The network failure beneath this one, if that is what it was. A model that answered with a refusal was reached.
    /// </summary>
    private static HttpRequestException? FindUnreached(Exception? broken)
    {
        while (broken is not (null or HttpRequestException))
            broken = broken.InnerException;
        return broken is HttpRequestException { StatusCode: null } unreached ? unreached : null;
    }

    /// <summary>A request had no known price.</summary>
    private static string TellPriceUnknown(EvalRunRecord run)
    {
        var model = new PriceUnknownHoles(run.Model);
        return MessageText.Format(ChecksUserText.PriceUnknown, model);
    }

    /// <summary>The limit is spent.</summary>
    private static string TellLimitReached(EvalRunRecord run)
    {
        var limit = new LimitReachedHoles(SpendingLimit.Describe(run.ShownIn));
        return MessageText.Format(ChecksUserText.LimitReached, limit);
    }

    /// <summary>The Eye's tools aren't the ones a person accepted.</summary>
    private static string TellToolsNotReady(ToolsetException unusable)
    {
        var reason = new ToolsNotReadyHoles(unusable.Message);
        return MessageText.Format(ChecksUserText.ToolsNotReady, reason);
    }

    /// <summary>The network never got a request to the model.</summary>
    private static string TellNotReached(HttpRequestException unreached)
    {
        var failure = new ModelNotReachedHoles(unreached.Message);
        return MessageText.Format(ChecksUserText.ModelNotReached, failure);
    }

    /// <summary>Anything else, by its kind and its own words.</summary>
    private static string TellBrokeOff(Exception broken)
    {
        var failure = new PlayBrokeOffHoles($"{broken.GetType().Name}: {broken.Message}");
        return MessageText.Format(ChecksUserText.PlayBrokeOff, failure);
    }
}

using LouisAgent.Abstractions.Messages;
using Nagwag.Bench.Checks.Messages.Holes.Scenes;
using Nagwag.Bench.Checks.Messages.Scenes;
using Nagwag.Bench.Checks.Scenes.Kept;

namespace Nagwag.Bench.Checks.Scenes.Stops;

/// <summary>Holds a trial to what it may use, over every start. It is asked before each request.</summary>
public static class TrialStops
{
    /// <summary>
    /// Why the next request may not go; none when it may. It has to fit under the limit at the most it can cost, so the
    /// trial never goes over.
    /// </summary>
    public static string? FindWhyNot(TrialPlan plan, TrialFile kept, decimal nextMostUsd)
    {
        if (kept.Requests < plan.MostRequests && kept.SpentUsd + nextMostUsd <= plan.MostUsd) return null;

        var used = new TrialStoppedHoles(kept.Requests, kept.SpentUsd, plan.MostRequests, plan.MostUsd);
        return MessageText.Format(SceneTrialText.LimitReached, used);
    }
}

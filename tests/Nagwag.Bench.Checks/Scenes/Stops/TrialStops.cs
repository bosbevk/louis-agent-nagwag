using LouisAgent.Abstractions.Messages;
using Nagwag.Bench.Checks.Messages.Holes.Scenes;
using Nagwag.Bench.Checks.Messages.Scenes;
using Nagwag.Bench.Checks.Scenes.Kept;

namespace Nagwag.Bench.Checks.Scenes.Stops;

/// <summary>What the whole trial may use, over every start. It is looked at before each request.</summary>
public static class TrialStops
{
    /// <summary>The most requests.</summary>
    public const int MostRequests = 300;

    /// <summary>The most money, in US dollars.</summary>
    public const decimal MostUsd = 1m;

    /// <summary>
    /// Why the next request may not go; none when it may. It has to fit under the limit at the most it can cost, so the
    /// trial never goes over.
    /// </summary>
    public static string? FindWhyNot(TrialFile kept, decimal nextMostUsd)
    {
        if (kept.Requests < MostRequests && kept.SpentUsd + nextMostUsd <= MostUsd) return null;

        var used = new TrialStoppedHoles(kept.Requests, kept.SpentUsd, MostRequests, MostUsd);
        return MessageText.Format(SceneTrialText.LimitReached, used);
    }
}

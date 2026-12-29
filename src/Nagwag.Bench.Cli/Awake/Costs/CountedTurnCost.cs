using LouisAgent.Core.Usage.Records;
using Nagwag.Packs.Watch.Movements.Looking;

namespace Nagwag.Bench.Cli.Awake.Costs;

/// <summary>What one turn of the AI that is woken costs, as the framework counts and prices its requests.</summary>
/// <param name="turn">The turn's scope, which hears of each request once that ended, also after the turn.</param>
internal sealed class CountedTurnCost(UsageScope turn) : ITurnCost
{
    /// <inheritdoc />
    public TurnSpent Read()
    {
        // Read once, since a request that was cut off may end just now.
        var requests = turn.Records;
        var unpriced = requests.Where(request => request.Cost is null).ToList();
        return new TurnSpent(requests.Sum(request => request.Cost?.Amount ?? 0), unpriced.Count,
            HasPrice: !unpriced.Any(SaysWhatItTook));
    }

    /// <summary>
    /// Whether a request says how many tokens it took. The framework prices every such request of a model it has a
    /// price for, so one with no cost is of a model without one. One that was cut off doesn't say.
    /// </summary>
    private static bool SaysWhatItTook(UsageRecord request) => request.Tokens is { Input: not null, Output: not null };
}

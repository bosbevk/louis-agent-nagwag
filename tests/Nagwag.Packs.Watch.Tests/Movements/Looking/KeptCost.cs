using Nagwag.Packs.Watch.Movements.Looking;

namespace Nagwag.Packs.Watch.Tests.Movements.Looking;

/// <summary>What a turn cost, as the test says, also after the turn.</summary>
internal sealed class KeptCost(TurnSpent spent) : ITurnCost
{
    /// <summary>What it cost so far.</summary>
    public TurnSpent Spent { get; set; } = spent;

    /// <inheritdoc />
    public TurnSpent Read() => Spent;
}

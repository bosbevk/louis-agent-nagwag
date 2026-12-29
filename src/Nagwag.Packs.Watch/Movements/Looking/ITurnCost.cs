namespace Nagwag.Packs.Watch.Movements.Looking;

/// <summary>
/// What one turn of the AI costs, the first word about its photo with it. It is asked anew each time, since a turn that
/// was left behind goes on costing.
/// </summary>
public interface ITurnCost
{
    /// <summary>What it cost so far.</summary>
    TurnSpent Read();
}

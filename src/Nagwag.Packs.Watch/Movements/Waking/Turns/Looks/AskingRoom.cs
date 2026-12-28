namespace Nagwag.Packs.Watch.Movements.Waking.Turns.Looks;

/// <summary>What a turn leaves for looks at its photo.</summary>
/// <param name="Looks">How many looks are left.</param>
/// <param name="Over">
/// Asked for a while before the turn's own end, so a question that hangs leaves the AI time to end with what it has.
/// </param>
internal sealed record AskingRoom(int Looks, CancellationToken Over)
{
    /// <summary>Whether another look may begin.</summary>
    public bool HasLook => Looks > 0 && !Over.IsCancellationRequested;

    /// <summary>The same with one look less.</summary>
    public AskingRoom UseOne() => this with { Looks = Looks - 1 };
}

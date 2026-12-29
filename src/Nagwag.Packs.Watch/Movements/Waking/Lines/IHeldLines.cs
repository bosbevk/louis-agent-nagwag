using Nagwag.Packs.Watch.Movements.Waking.Words;

namespace Nagwag.Packs.Watch.Movements.Waking.Lines;

/// <summary>
/// What the waking says of the sensors' lines of movement, which are held while it looks after them, and never for
/// longer than <see cref="WakeLimits.MostHeld"/>.
/// </summary>
internal interface IHeldLines
{
    /// <summary>The AI can look, so from now on it looks after what moves.</summary>
    void LookAfter();

    /// <summary>A turn begins, for all that is held now. What is held later waits for the next one.</summary>
    void BeginTurn();

    /// <summary>The person knows of what this turn saw, so its lines go to the log alone.</summary>
    void DropSeen(IReadOnlyList<Moved> moved);

    /// <summary>The turn saw a photo that says nothing of who was noticed, so its lines are shown, as one.</summary>
    void ShowSeen(IReadOnlyList<Moved> moved);

    /// <summary>The person has read of these movements, so no line of them may follow, wherever it waits.</summary>
    void Withdraw(IReadOnlyList<Moved> moved);

    /// <summary>Nobody can look: what is held is shown, and each movement from now on as it comes.</summary>
    void GiveUp();

    /// <summary>Shows what is held, as when its visit is over and no turn took it.</summary>
    void ShowHeld();

    /// <summary>Quiet drops what is held, as the chat drops what waits to be said.</summary>
    void SetQuiet(bool quiet);
}

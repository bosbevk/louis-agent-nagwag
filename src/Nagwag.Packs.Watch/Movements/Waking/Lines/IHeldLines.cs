using Nagwag.Packs.Watch.Movements.Waking.Words;

namespace Nagwag.Packs.Watch.Movements.Waking.Lines;

/// <summary>What the waking says of the sensors' lines of movement, which are held while it looks after them.</summary>
internal interface IHeldLines
{
    /// <summary>The AI can look, so from now on it looks after what moves.</summary>
    void LookAfter();

    /// <summary>A photo of these movements was seen, so their lines go to the log alone.</summary>
    void Saw(IReadOnlyList<Moved> moved);

    /// <summary>Nobody can look: what is held is shown, and each movement from now on as it comes.</summary>
    void GiveUp();

    /// <summary>Shows what is held, as when its visit is over and no turn took it.</summary>
    void ShowHeld();

    /// <summary>Quiet drops what is held, as the chat drops what waits to be said.</summary>
    void SetQuiet(bool quiet);
}

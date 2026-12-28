using Nagwag.Packs.Watch.Messages.AwakeTool;
using Nagwag.Packs.Watch.Movements.Holding;
using Nagwag.Packs.Watch.Photos;

namespace Nagwag.Packs.Watch.Movements.Waking.Turns.Looks;

/// <summary>What one call of the look may do in the turn it was made in, which the turn decides.</summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md">the framework's ADR 0040: records for values, classes for things</seealso>
internal abstract record TurnLook
{
    private TurnLook()
    {
    }

    /// <summary>The turn's first look, which takes its one photo.</summary>
    /// <param name="Photo">What says before each ask of the camera whether it may be asked.</param>
    /// <param name="Asking">What the turn leaves for questions.</param>
    internal sealed record First(PhotoAttempt Photo, AskingRoom Asking) : TurnLook;

    /// <summary>A later one, which has a question answered about the photo that was read already.</summary>
    /// <param name="Photo">That photo, whole.</param>
    /// <param name="Asking">What the turn leaves for questions.</param>
    internal sealed record Again(EyePhoto Photo, AskingRoom Asking) : TurnLook;

    /// <summary>No look, and what the AI is told of that.</summary>
    /// <param name="Why">The words.</param>
    internal sealed record None(AwakeToolMessage Why) : TurnLook;
}

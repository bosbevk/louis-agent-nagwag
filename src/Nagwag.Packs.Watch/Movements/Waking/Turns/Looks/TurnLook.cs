using Nagwag.Packs.Watch.Marks;
using Nagwag.Packs.Watch.Movements.Holding;
using Nagwag.Packs.Watch.Photos;

namespace Nagwag.Packs.Watch.Movements.Waking.Turns.Looks;

/// <summary>What one call of a look may do in the turn it was made in, which the turn decides.</summary>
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

    /// <summary>A closer look at one marked place of the photo that was read already.</summary>
    /// <param name="Photo">That photo, whole.</param>
    /// <param name="Mark">The place, with its label.</param>
    /// <param name="Called">What the AI calls the place: its label, or the id of whoever is there.</param>
    /// <param name="Asking">What the turn leaves after this look.</param>
    internal sealed record Closer(EyePhoto Photo, LabelledMark Mark, string Called, AskingRoom Asking) : TurnLook;

    /// <summary>No look, and what the AI is told of that.</summary>
    /// <param name="Told">The words.</param>
    internal sealed record None(string Told) : TurnLook;
}

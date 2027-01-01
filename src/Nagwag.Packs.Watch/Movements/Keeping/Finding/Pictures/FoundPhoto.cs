using LouisAgent.Abstractions.Messages;
using Nagwag.Packs.Watch.Messages.EventTool;
using Nagwag.Packs.Watch.Messages.EventTool.Holes;
using Nagwag.Packs.Watch.Photos;
using Nagwag.Packs.Watch.Photos.Showing.Marked;
using Nagwag.Packs.Watch.Reading.Form;

namespace Nagwag.Packs.Watch.Movements.Keeping.Finding.Pictures;

/// <summary>One kept photo that was found.</summary>
/// <param name="Event">The name of its event.</param>
/// <param name="Number">Its number there, from 1.</param>
/// <param name="At">When it was taken, with its day, as the person's clock had it.</param>
/// <param name="Words">What was read on it that fits. A model wrote it, so it is text from outside.</param>
/// <param name="Photo">The photo itself, which never goes to the AI in the chat.</param>
/// <param name="Sight">What was found and read on it; none where nothing looked for people.</param>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md">the framework's ADR 0040: records for values, classes for things</seealso>
public sealed record FoundPhoto(string Event, int Number, string At, string Words, EyePhoto Photo,
    KeptSight? Sight = null)
{
    /// <summary>Its day, time and event, which stand above it on the person's screen and in the chat alike.</summary>
    public string TellWhich()
    {
        var which = new WhichPhotoHoles(At, Event, Number);
        return MessageText.Format(KeptPhotoMessage.Which, which);
    }

    /// <summary>The photo for the person's screen, with the person finder's boxes where it has them.</summary>
    internal OfferedPhoto ToOffer() =>
        new(Photo, Sight?.ToMarks(), PeopleSeen.CannotTell, Sight?.Story?.Persons.Count ?? 0);
}

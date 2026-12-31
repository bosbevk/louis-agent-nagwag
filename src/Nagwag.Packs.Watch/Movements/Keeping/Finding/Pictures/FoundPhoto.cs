using LouisAgent.Abstractions.Messages;
using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Packs.Watch.Marks;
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
/// <param name="People">
/// Everybody who was read on it, by the name they had or what they are, and where; none where no place was given.
/// </param>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md">the framework's ADR 0040: records for values, classes for things</seealso>
public sealed record FoundPhoto(string Event, int Number, string At, string Words, EyePhoto Photo,
    IReadOnlyList<(string Name, ViewArea? Area)> People)
{
    /// <summary>Its day, time and event, which stand above it on the person's screen and in the chat alike.</summary>
    public string TellWhich()
    {
        var which = new WhichPhotoHoles(At, Event, Number);
        return MessageText.Format(KeptPhotoMessage.Which, which);
    }

    /// <summary>The photo for the person's screen, with a box round everybody who has a place.</summary>
    internal OfferedPhoto ToOffer()
    {
        LabelledMark[] marks =
        [
            .. from person in People.Select((one, at) => (one.Name, one.Area, At: at))
            where person.Area is not null
            select new LabelledMark(new PhotoMark(person.Area!, MarkKind.Person, "", "", person.At), person.Name)
        ];
        return new OfferedPhoto(Photo, People.Count == 0 ? null : new LabelledMarks(marks), PeopleSeen.CannotTell,
            People.Count);
    }
}

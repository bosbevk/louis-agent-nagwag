using Nagwag.Packs.Watch.Marks;
using Nagwag.Packs.Watch.Photos;
using Nagwag.Packs.Watch.Reading.Form;

namespace Nagwag.Packs.Watch.Movements.Waking.Offering;

/// <summary>A photo the person was told of, and what goes on the copy of it that they may ask to see.</summary>
/// <param name="Photo">The photo as it was taken.</param>
/// <param name="Marks">What is drawn on the copy; none at all when nobody was asked where anything is.</param>
/// <param name="People">How many people the photo shows, by the reader's count or its list.</param>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md">the framework's ADR 0040: records for values, classes for things</seealso>
internal sealed record OfferedPhoto(EyePhoto Photo, LabelledMarks? Marks = null,
    PeopleSeen People = PeopleSeen.CannotTell)
{
    /// <summary>
    /// How it was opened. People who were counted and stand in no box are said, so that no box never looks like nobody.
    /// </summary>
    /// <param name="isMarked">Whether the copy with the marks was the one that opened.</param>
    public ShownPhoto TellShown(bool isMarked)
    {
        var showsSomebody = isMarked && Marks is { HasSomebody: true };
        return Marks is not null && People is PeopleSeen.One or PeopleSeen.MoreThanOne && !showsSomebody
            ? ShownPhoto.WithNobodyMarked
            : ShownPhoto.Shown;
    }
}

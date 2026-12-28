using Nagwag.Packs.Watch.Marks;
using Nagwag.Packs.Watch.Photos;
using Nagwag.Packs.Watch.Reading.Form;

namespace Nagwag.Packs.Watch.Movements.Waking.Offering;

/// <summary>A photo the person was told of, and what goes on the copy of it that they may ask to see.</summary>
/// <param name="Photo">The photo as it was taken.</param>
/// <param name="Marks">What is drawn on the copy; none at all when nobody was asked where anything is.</param>
/// <param name="People">How many people the photo shows, by the reader's count or its list.</param>
/// <param name="Listed">How many people the reader listed, whether or not it could say where they are.</param>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md">the framework's ADR 0040: records for values, classes for things</seealso>
internal sealed record OfferedPhoto(EyePhoto Photo, LabelledMarks? Marks = null,
    PeopleSeen People = PeopleSeen.CannotTell, int Listed = 0)
{
    /// <summary>What it is found by for as long as it is kept, so nothing else holds on to its picture.</summary>
    public Guid Id { get; } = Guid.NewGuid();

    /// <summary>The fewest people it shows, by the reader's list and its count.</summary>
    private int FewestPeople => Math.Max(Listed, People switch
    {
        PeopleSeen.MoreThanOne => 2,
        PeopleSeen.One => 1,
        _ => 0
    });

    /// <summary>
    /// How it was opened. Whoever and whatever the person was told of and has no box is said, so that no box never
    /// looks like nobody.
    /// </summary>
    /// <param name="isMarked">Whether the copy with the marks was the one that opened.</param>
    public ShownPhoto TellShown(bool isMarked)
    {
        if (Marks is null) return ShownPhoto.Shown;

        var boxed = isMarked ? Marks.People : 0;
        if (boxed == 0 && FewestPeople > 0) return ShownPhoto.WithNobodyMarked;

        var lacksThings = !isMarked && Marks.HasLetters;
        return boxed < FewestPeople || lacksThings ? ShownPhoto.WithSomethingUnmarked : ShownPhoto.Shown;
    }
}

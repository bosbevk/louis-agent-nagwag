using LouisAgent.Abstractions.Messages;
using Nagwag.Packs.Watch.Marks;
using Nagwag.Packs.Watch.Marks.Checking;
using Nagwag.Packs.Watch.Messages.Marks;
using Nagwag.Packs.Watch.Messages.Marks.Holes;
using Nagwag.Packs.Watch.Reading.Form;

namespace Nagwag.Packs.Watch.Photos.Showing.Marked;

/// <summary>A photo for the person's screen, and what goes on the copy of it that they see.</summary>
/// <param name="Photo">The photo as it was taken.</param>
/// <param name="Marks">What is drawn on the copy; none at all when nobody was asked where anything is.</param>
/// <param name="People">How many people the photo shows, by the reader's count or its list.</param>
/// <param name="Listed">How many people the reader listed, whether or not it could say where they are.</param>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md">the framework's ADR 0040: records for values, classes for things</seealso>
public sealed record OfferedPhoto(EyePhoto Photo, LabelledMarks? Marks = null,
    PeopleSeen People = PeopleSeen.CannotTell, int Listed = 0)
{
    /// <summary>The most that is named one by one, so the sentence stays short.</summary>
    private const int MostNamed = 3;

    /// <summary>What it is found by for as long as it is kept, so nothing else holds on to its picture.</summary>
    public Guid Id { get; } = Guid.NewGuid();

    /// <summary>Whether it stands on a page with others, where it is shown small.</summary>
    public bool IsOnPage { get; init; }

    /// <summary>Whether a reader saw anybody in it.</summary>
    public bool ShowsSomebody => FewestPeople > 0 || Marks is { People: > 0 };

    /// <summary>The fewest people it shows, by the reader's list and its count.</summary>
    private int FewestPeople => Math.Max(Listed, People switch
    {
        PeopleSeen.MoreThanOne => 2,
        PeopleSeen.One => 1,
        _ => 0
    });

    /// <summary>
    /// This one with what an earlier offer of the same photo had and it lacks: the boxes round people when it has
    /// none, and the larger count, since the person was told of them. A box where this one has an animal goes, and is
    /// counted no more.
    /// </summary>
    public OfferedPhoto KeepFrom(OfferedPhoto earlier)
    {
        var somebody = earlier.Marks?.Somebody ?? [];
        IReadOnlyList<LabelledMark> people = [.. somebody.Where(box => !IsAnimal(box))];
        var boxes = Marks is { People: > 0 } ? [] : people;
        var counted = earlier.FewestPeople - (somebody.Count - people.Count);
        return this with
        {
            Marks = boxes.Count == 0 ? Marks ?? earlier.Marks : (Marks ?? new LabelledMarks([])).Add(boxes),
            People = counted <= FewestPeople ? People : counted > 1 ? PeopleSeen.MoreThanOne : PeopleSeen.One,
            Listed = Math.Max(Listed, earlier.Listed)
        };

        bool IsAnimal(LabelledMark box) =>
            Marks is { Animals: var animals } && animals.Any(animal => Overlap.AreAlike(animal, box.Mark.Area));
    }

    /// <summary>
    /// How it was opened. Whoever and whatever the person was told of and has no box is said, so that no box never
    /// looks like nobody. It goes by the count and the list, so a photo with no box at all is said to have none also
    /// when they have nobody: the words may still have told of somebody.
    /// </summary>
    /// <param name="isMarked">Whether the copy with the marks was the one that opened.</param>
    public OpenedPhoto TellShown(bool isMarked)
    {
        if (Marks is null) return new OpenedPhoto(ShownPhoto.Shown, isMarked);

        var boxed = isMarked ? Marks.People : 0;
        var lacksPeople = boxed < FewestPeople;
        IReadOnlyList<string> things = isMarked ? Marks.Unplaced : [.. Marks.Things, .. Marks.Unplaced];
        var how = (lacksPeople, boxed, things.Count) switch
        {
            (true, 0, _) => ShownPhoto.WithNobodyMarked,
            // The finder's boxes promise nobody, so none round a person is nothing to tell.
            (false, 0, 0) when Marks.AreFound => ShownPhoto.Shown,
            (false, 0, 0) when !isMarked || People is PeopleSeen.CannotTell => ShownPhoto.WithNoBox,
            (false, _, 0) => ShownPhoto.Shown,
            _ => ShownPhoto.WithSomethingUnmarked
        };
        return new OpenedPhoto(how, isMarked, things.Count is 0 or > MostNamed ? "" : Name(things, lacksPeople));
    }

    /// <summary>These things in one line, after the people when any of them has no box.</summary>
    private static string Name(IReadOnlyList<string> things, bool lacksPeople)
    {
        string[] all =
        [
            .. lacksPeople ? [MessageText.Format(MarkMessage.Everybody)] : (string[])[],
            .. things.Select(NameOne)
        ];
        if (all.Length == 1) return all[0];

        var both = new BothHoles(string.Join(", ", all.SkipLast(1)), all[^1]);
        return MessageText.Format(MarkMessage.Both, both);
    }

    /// <summary>One thing as a sentence names it. Our own word for one with no good name stands as it is.</summary>
    private static string NameOne(string thing) => thing == MessageText.Format(MarkMessage.AThing)
        ? thing
        : MessageText.Format(MarkMessage.TheThing, new NameHoles(thing));
}

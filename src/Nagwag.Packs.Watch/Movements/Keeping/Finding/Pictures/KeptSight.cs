using LouisAgent.Choices;
using Nagwag.Packs.Watch.Marks;
using Nagwag.Packs.Watch.Marks.Telling;
using Nagwag.Packs.Watch.Movements.Recording.Finds;
using Nagwag.Packs.Watch.Photos;
using Nagwag.Packs.Watch.Photos.Showing.Marked;
using Nagwag.Packs.Watch.Reading.People.Postures;
using Nagwag.Packs.Watch.Reading.Story;
using Nagwag.Packs.Watch.Spotting.Boxes;

namespace Nagwag.Packs.Watch.Movements.Keeping.Finding.Pictures;

/// <summary>What the person finder drew on a kept photo, and what was read on it beside that.</summary>
/// <param name="Boxes">Its boxes, vehicles too.</param>
/// <param name="Story">The whole answer about the photo; none when no model gave one.</param>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md">the framework's ADR 0040: records for values, classes for things</seealso>
public sealed record KeptSight(IReadOnlyList<SpottedBox> Boxes, StoryReading? Story)
{
    /// <summary>The other things it found, such as a bag; none in an older event.</summary>
    public IReadOnlyList<SpottedThing> Things { get; init; } = [];

    /// <summary>
    /// A copy of this photo as it opens for the person, with its boxes and their words; none when there is nothing to
    /// draw. It is for a person's eyes alone, and never goes to any AI.
    /// </summary>
    public byte[]? DrawOn(EyePhoto photo)
    {
        if (ToMarks() is not { } marks) return null;

        var offered = new OfferedPhoto(photo, marks);
        return PhotoMarker.Draw(offered);
    }

    /// <summary>
    /// The marks for the person's screen, as on a photo of now; none when there is nothing to draw. Nobody has a
    /// number, since "man 1" of one chat is another one in the next.
    /// </summary>
    internal LabelledMarks? ToMarks()
    {
        SpottedBox[] people = [.. Boxes.Where(box => box.Kind is SpottedKind.Person)];
        var story = Story ?? new StoryReading(people.Length, WritingToYou: false, [], [], Changed: "", CannotSee: "");
        var found = new FoundMarks(people, story.Count ?? 0, Boxes) { Things = Things };
        if (found.MarkStory(story) is not { } marks) return null;

        var seen = story.Persons.Select(person => person.Seen).ToList();
        return LabelledMarks.Of(marks, [.. seen.Select(one => one.Word.Wire())],
            [.. seen.Select(one => new PlateWords(one.Looks.TellClothing(), one.Posture.TellOnPhoto()))]);
    }
}

using LouisAgent.Abstractions.Messages;
using Nagwag.Packs.Watch.Messages.ViewTool;
using Nagwag.Packs.Watch.Messages.ViewTool.Holes;
using Nagwag.Packs.Watch.People;
using Nagwag.Packs.Watch.Photos.Showing;
using Nagwag.Packs.Watch.Reading.Failures;
using Nagwag.Packs.Watch.Reading.Form;

namespace Nagwag.Packs.Watch.Photos.Describing;

/// <summary>
/// What the AI hears of a photo that a model read, or of one that wasn't read. What the form holds as a choice is told
/// in our words, and what the reader wrote itself only inside a frame.
/// </summary>
internal static class ReadingWords
{
    /// <summary>What the reader made of one photo.</summary>
    /// <param name="reading">The form it filled in.</param>
    /// <param name="words">What frames its own words, under the tool's name.</param>
    /// <param name="things">What it marked in the photo, a line for each, with the letter to point by.</param>
    public static string Tell(PictureReading reading, PhotoWords words, IReadOnlyList<string>? things = null)
    {
        var people = MessageText.Format(MessageOf(reading.People));
        var judged = reading.WritingToYou
            ? $"{people} {MessageText.Format(ViewToolMessage.WritingToYou)}"
            : people;

        IEnumerable<string> lines =
        [
            .. List(ViewToolMessage.SeenHeading, [.. reading.Seen.Select(line => line.What)]),
            .. List(ViewToolMessage.CannotTellHeading, reading.CannotTell),
            .. things ?? []
        ];
        var read = new ReadHoles(judged, words.Frame(string.Join('\n', lines)));
        return MessageText.Format(ViewToolMessage.Read, read);
    }

    /// <summary>Everybody in the photo by the name they have on it, in one line; nothing when nobody has one.</summary>
    public static IReadOnlyList<string> TellNames(IReadOnlyList<SeenPerson> names)
    {
        if (names.Count == 0) return [];

        var people = names.Select(person => string.Join(", ", [person.TellName(), .. person.Looks.TellKnown()]));
        var named = new NamedHoles(string.Join("; ", people));
        return [MessageText.Format(ViewToolMessage.Names, named)];
    }

    /// <summary>
    /// Whether the AI is told of this reading that the reader couldn't tell if anybody is in the photo. Whoever tells
    /// the person asks it here, so the two never hear different things.
    /// </summary>
    public static bool LeavesPeopleUnknown(PictureReading reading) =>
        MessageOf(reading.People) == ViewToolMessage.PeopleUnknown;

    /// <summary>Why a photo wasn't read, always with that nobody knows what it shows.</summary>
    public static string TellFailure(ReadingFailure why) => MessageText.Format(why switch
    {
        ReadingFailure.TooBig => ViewToolMessage.TooBig,
        ReadingFailure.TimedOut => ViewToolMessage.TimedOut,
        ReadingFailure.Refused => ViewToolMessage.Refused,
        ReadingFailure.CutShort => ViewToolMessage.CutShort,
        ReadingFailure.NotTheForm => ViewToolMessage.NotTheForm,
        ReadingFailure.BadRequest => ViewToolMessage.BadRequest,
        _ => ViewToolMessage.ModelFailed
    });

    /// <summary>How the number of people is said. Any answer but a number is that it can't tell.</summary>
    private static ViewToolMessage MessageOf(PeopleSeen people) => people switch
    {
        PeopleSeen.None => ViewToolMessage.Nobody,
        PeopleSeen.One => ViewToolMessage.OnePerson,
        PeopleSeen.MoreThanOne => ViewToolMessage.MorePeople,
        _ => ViewToolMessage.PeopleUnknown
    };

    /// <summary>These lines under their heading, or nothing when there are none.</summary>
    private static IReadOnlyList<string> List(ViewToolMessage heading, IReadOnlyList<string> lines) =>
        lines.Count == 0 ? [] : [MessageText.Format(heading), .. lines.Select(TellLine)];

    /// <summary>One of the reader's own lines.</summary>
    private static string TellLine(string line)
    {
        var words = new LineHoles(line);
        return MessageText.Format(ViewToolMessage.Line, words);
    }
}

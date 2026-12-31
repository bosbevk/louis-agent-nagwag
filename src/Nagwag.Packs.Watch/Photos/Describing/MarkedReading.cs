using LouisAgent.Abstractions.Messages;
using Nagwag.Packs.Watch.Marks;
using Nagwag.Packs.Watch.Messages.Marks;
using Nagwag.Packs.Watch.People;
using Nagwag.Packs.Watch.People.Telling;
using Nagwag.Packs.Watch.Photos.Describing.Checking;
using Nagwag.Packs.Watch.Photos.Showing;
using Nagwag.Packs.Watch.Photos.Showing.Marked;
using Nagwag.Packs.Watch.Reading;
using Nagwag.Packs.Watch.Reading.Failures;
using Nagwag.Packs.Watch.Reading.Form;
using Nagwag.Packs.Watch.Reading.People;

namespace Nagwag.Packs.Watch.Photos.Describing;

/// <summary>
/// Reads a photo the person asked for and has open already, and lets its marked copy follow. What the AI hears and
/// what stands on that copy come from one and the same reading, and no model gets the copy.
/// </summary>
/// <param name="reader">What reads it.</param>
/// <param name="screen">Where the person is told what the reader couldn't tell, and what has no mark.</param>
/// <param name="people">Numbers the people it lists, the same one that numbers the watchman's.</param>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0016-camera-captures-are-returned-by-reference.md">decision record 0016: camera captures are returned by reference</seealso>
internal sealed class MarkedReading(PictureReader reader, IPhotoScreen screen, PeopleInThisChat people)
{
    /// <summary>What holds the people a model tells of against the person finder; none without a finder.</summary>
    public IPeopleCheck? Check { get; init; }

    /// <summary>
    /// What the AI hears of this photo, or why it wasn't read, once the marks it got are on the person's screen.
    /// </summary>
    /// <param name="photo">The photo as it opened, without marks.</param>
    /// <param name="opener">What opened it, which alone knows whether it is still the last one.</param>
    /// <param name="words">What frames the reader's own words, under the tool's name.</param>
    /// <param name="cancellationToken">A person's stop.</param>
    public async Task<string> ReadAsync(OfferedPhoto photo, PhotoOpener opener, PhotoWords words,
        CancellationToken cancellationToken)
    {
        try
        {
            if (reader.GivesPlaces) return await ReadPlacesAsync(photo, opener, words, cancellationToken);

            // Nothing can be marked with such a model, so it isn't asked for more than the reading.
            var picture = photo.Photo.ToPictureToRead();
            var (read, whoSaidWhat) = await CheckAsync(photo.Photo, picture,
                async () => new LookReading(await reader.ReadAsync([picture], cancellationToken), []),
                cancellationToken);
            TellPeopleUnknown(read.Reading);
            return string.Join('\n', [ReadingWords.Tell(read.Reading, words), .. whoSaidWhat]);
        }
        catch (ReadingFailedException failure)
        {
            return ReadingWords.TellFailure(failure.Why);
        }
    }

    /// <summary>The same from a model that also says where everybody and everything is.</summary>
    private async Task<string> ReadPlacesAsync(OfferedPhoto photo, PhotoOpener opener, PhotoWords words,
        CancellationToken stop)
    {
        // As for the watch's own photo, only our words about the people of this chat go along, and no photo of them.
        var listed = people.List();
        var picture = photo.Photo.ToPictureToRead();
        var (look, whoSaidWhat) = await CheckAsync(photo.Photo, picture,
            () => reader.ReadLookAsync(picture, listed, stop), stop);
        var reading = look.Reading with { People = look.MostPeople };
        TellPeopleUnknown(reading);

        // The watch may have named somebody since that list was made, so it goes along for whom the reader knew of.
        var names = people.Name(look, listed);
        people.NoteShown(names);
        var marks = look.Marks is { } places
            ? LabelledMarks.Of(places, [.. names.Select(person => person.TellName())],
                [.. names.Select(person => person.TellPlate())])
            : null;
        var marked = photo with { Marks = marks, People = reading.People, Listed = names.Count };
        var isMarked = await FollowAsync(marked, opener, stop);

        // A letter that stands on no photo in front of them points nowhere, so the AI is given none then.
        string[] pointing = isMarked && marks is { HasLetters: true }
            ? [MessageText.Format(MarkMessage.HowToPoint)]
            : [];
        var told = ReadingWords.Tell(reading, words, marks?.TellThings(byLetter: isMarked) ?? []);
        return string.Join('\n', [told, .. whoSaidWhat, .. pointing, .. PeopleWords.Tell(names, wasAskedFor: true)]);
    }

    /// <summary>The description, held against the finder where there is one, and who said what of people.</summary>
    private async Task<(LookReading Look, IReadOnlyList<string> WhoSaidWhat)> CheckAsync(EyePhoto photo,
        PictureToRead picture, Func<Task<LookReading>> describe, CancellationToken stop)
    {
        if (Check is null) return (await describe(), []);

        var held = await Check.ReadAsync(photo, picture, describe, stop);
        return (held.Look, [held.WhoSaidWhat]);
    }

    /// <summary>Lets the marked copy follow, tells the person how that went, and says whether it opened.</summary>
    private async Task<bool> FollowAsync(OfferedPhoto marked, PhotoOpener opener, CancellationToken stop)
    {
        if (marked.Marks is null) return false;

        var opened = await opener.FollowAsync(marked, stop);
        stop.ThrowIfCancellationRequested();
        if (opened is not null) screen.TellFollowed(opened);
        return opened is { IsMarked: true };
    }

    /// <summary>
    /// Tells the person when the reader couldn't tell whether anybody is in it. The AI is asked again only after its
    /// tool ends, so they read this before anything it says.
    /// </summary>
    private void TellPeopleUnknown(PictureReading reading)
    {
        if (ReadingWords.LeavesPeopleUnknown(reading)) screen.ShowPeopleUnknown();
    }
}

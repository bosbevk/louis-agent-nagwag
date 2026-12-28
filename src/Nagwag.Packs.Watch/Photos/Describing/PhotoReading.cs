using LouisAgent.Abstractions.Messages;
using Nagwag.Packs.Watch.Messages.ViewTool;
using Nagwag.Packs.Watch.Photos.Showing;
using Nagwag.Packs.Watch.Reading;
using Nagwag.Packs.Watch.Reading.Failures;

namespace Nagwag.Packs.Watch.Photos.Describing;

/// <summary>What reads a photo the person is shown, where one may be read.</summary>
/// <param name="reader">What reads it, or none while no picture may go to a model.</param>
/// <param name="screen">Where the person is told that the reader couldn't tell whether anybody is in it.</param>
/// <param name="tryTakeReading">Asked before each reading, which uses up what it allows: the program's rule.</param>
/// <param name="sight">Whether that model sees pictures, which says why there is no reader.</param>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0016-camera-captures-are-returned-by-reference.md">decision record 0016: camera captures are returned by reference</seealso>
public sealed class PhotoReading(PictureReader? reader, IPhotoScreen screen, Func<bool> tryTakeReading,
    PictureSight sight = PictureSight.Yes) : IShownPhotoReading
{
    /// <summary>How the reader's words are framed, under the name of the tool that showed the photo.</summary>
    private static readonly PhotoWords Words = new(nameof(PhotoTools.ShowPhoto));

    /// <inheritdoc />
    public Task<string> TellAsync(EyePhoto photo, string? whyNotShown, CancellationToken cancellationToken)
    {
        // Only a picture the person was given goes to a model.
        if (whyNotShown is not null) return Told(ViewToolMessage.NotSent);
        if (reader is null)
        {
            return Told(sight == PictureSight.No
                ? ViewToolMessage.ShownCantSee
                : ViewToolMessage.ShownSwitchedOff);
        }

        return tryTakeReading()
            ? ReadAsync(reader, photo, Words, screen, cancellationToken)
            : Told(ViewToolMessage.ShownNotRead);
    }

    /// <summary>
    /// What the reader made of this photo, or why it wasn't read. The person is told at once when it couldn't tell
    /// whether anybody is in it.
    /// </summary>
    internal static async Task<string> ReadAsync(PictureReader reader, EyePhoto photo, PhotoWords words,
        IPhotoScreen screen, CancellationToken cancellationToken)
    {
        try
        {
            var reading = await reader.ReadAsync([photo.ToPictureToRead()], cancellationToken);
            // The AI is asked again only after its tool ends, so the person reads this before anything it says.
            if (ReadingWords.LeavesPeopleUnknown(reading)) screen.ShowPeopleUnknown();
            return ReadingWords.Tell(reading, words);
        }
        catch (ReadingFailedException failure)
        {
            return ReadingWords.TellFailure(failure.Why);
        }
    }

    /// <summary>Why it wasn't read, in our own words.</summary>
    private static Task<string> Told(ViewToolMessage why) => Task.FromResult(MessageText.Format(why));
}

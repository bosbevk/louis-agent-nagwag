using LouisAgent.Abstractions.Messages;
using Nagwag.Packs.Watch.Messages.ViewTool;
using Nagwag.Packs.Watch.People;
using Nagwag.Packs.Watch.Photos.Describing.Checking;
using Nagwag.Packs.Watch.Photos.Showing;
using Nagwag.Packs.Watch.Photos.Showing.Marked;
using Nagwag.Packs.Watch.Reading;

namespace Nagwag.Packs.Watch.Photos.Describing;

/// <summary>What reads a photo the person is shown, where one may be read.</summary>
/// <param name="reader">What reads it, or none while no picture may go to a model.</param>
/// <param name="screen">Where the person is told what the reader couldn't tell, and what has no mark.</param>
/// <param name="tryTakeReading">Asked before each reading, which uses up what it allows: the program's rule.</param>
/// <param name="people">Numbers the people it lists.</param>
/// <param name="sight">Whether that model sees pictures, which says why there is no reader.</param>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0016-camera-captures-are-returned-by-reference.md">decision record 0016: camera captures are returned by reference</seealso>
public sealed class PhotoReading(PictureReader? reader, IPhotoScreen screen, Func<bool> tryTakeReading,
    PeopleInThisChat people, PictureSight sight = PictureSight.Yes) : IShownPhotoReading
{
    /// <summary>How the reader's words are framed, under the name of the tool that showed the photo.</summary>
    private static readonly PhotoWords Words = new(nameof(PhotoTools.ShowPhoto));

    /// <summary>What holds the people it tells of against the person finder; none where there is no finder.</summary>
    internal IPeopleCheck? Check { get; init; }

    /// <inheritdoc />
    public Task<string> TellAsync(OfferedPhoto photo, PhotoOpener opener, string? whyNotShown,
        CancellationToken cancellationToken)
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
            ? new MarkedReading(reader, screen, people) { Check = Check }
                .ReadAsync(photo, opener, Words, cancellationToken)
            : Told(ViewToolMessage.ShownNotRead);
    }

    /// <summary>Why it wasn't read, in our own words.</summary>
    private static Task<string> Told(ViewToolMessage why) => Task.FromResult(MessageText.Format(why));
}

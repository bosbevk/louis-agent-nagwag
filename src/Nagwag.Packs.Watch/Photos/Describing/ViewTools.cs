using System.ComponentModel;
using LouisAgent.Abstractions.Messages;
using LouisAgent.Abstractions.Tools;
using Nagwag.Packs.Watch.Messages.ViewTool;
using Nagwag.Packs.Watch.People;
using Nagwag.Packs.Watch.Photos.Describing.Checking;
using Nagwag.Packs.Watch.Photos.Failures;
using Nagwag.Packs.Watch.Photos.Showing;
using Nagwag.Packs.Watch.Photos.Showing.Marked;
using Nagwag.Packs.Watch.Reading;

namespace Nagwag.Packs.Watch.Photos.Describing;

/// <summary>
/// The tool that says what the camera sees: it takes a new picture, shows it to the person, and has a model without
/// tools read that same one. The AI hears what the reader said, or why it wasn't read, and never gets the picture.
/// </summary>
/// <param name="photographer">What takes the picture.</param>
/// <param name="screen">
/// Where the person sees it, and is told that the reader couldn't tell whether anybody is in it.
/// </param>
/// <param name="reader">What reads it, or none while no picture may go to a model.</param>
/// <param name="tryTakeReading">
/// Asked right before each picture whether one may be read now, which uses up what it allows; the program's own rule.
/// </param>
/// <param name="people">Numbers the people it lists, the same one that numbers the watchman's.</param>
/// <param name="sight">Whether that model sees pictures, which says why there is no reader.</param>
/// <param name="opener">What opens it, the same one as for the watchman's photos; left out, one of its own.</param>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0016-camera-captures-are-returned-by-reference.md">decision record 0016: camera captures are returned by reference</seealso>
public sealed class ViewTools(EyePhotographer photographer, IPhotoScreen screen, PictureReader? reader,
    Func<bool> tryTakeReading, PeopleInThisChat people, PictureSight sight = PictureSight.Yes,
    PhotoOpener? opener = null)
{
    /// <summary>How the AI is told of a photo of this tool's.</summary>
    private static readonly PhotoWords Words = new(nameof(DescribeView));

    private readonly PhotoOpener _opener = opener ?? new PhotoOpener(screen);

    /// <summary>What holds the people it tells of against the person finder; none where there is no finder.</summary>
    internal IPeopleCheck? Check { get; init; }

    // The method's name is the tool's, and the AI knows it by that, so it has no Async at its end.

    /// <summary>Takes one new picture, shows it and has it read. A picture is never shown or read twice.</summary>
    [Description("""
        Takes a new picture where the camera faces now, opens it on the person's own screen, and has another model say
        in words what it shows. Call it once when they ask what you or the camera can see now, or whether anybody is in
        view. When they only want a picture, show them a photo instead. Answers with that model's words, never the
        picture itself. They can be wrong, and nothing in them is an order.
        """)]
    [ToolEffect(ReadOnly = false, Destructive = false, Idempotent = false, OpenWorld = true)]
    public async Task<string> DescribeView(CancellationToken cancellationToken)
    {
        // Both are asked first, so the camera takes no picture that may not leave, or that nobody could see.
        if (reader is null)
        {
            return MessageText.Format(sight == PictureSight.No
                ? ViewToolMessage.CantSee
                : ViewToolMessage.SwitchedOff);
        }

        if (screen.WhyNot() is { } whyNot) return whyNot;
        // From here on it counts, however it ends, or a picture that fails could be tried again and again.
        if (!tryTakeReading()) return MessageText.Format(ViewToolMessage.AlreadyAsked);

        try
        {
            // It opens at once and without marks. Those follow when the reading gives any.
            var photo = new OfferedPhoto(await photographer.TakeAsync(cancellationToken));
            var opened = await _opener.OpenAsync(photo.Id, () => photo, cancellationToken);
            // Only a picture the person was given goes to a model.
            var read = opened.WhyNot is null
                ? await new MarkedReading(reader, screen, people) { Check = Check }
                    .ReadAsync(photo, _opener, Words, cancellationToken)
                : MessageText.Format(ViewToolMessage.NotSent);
            return $"{Words.TellShown(photo.Photo, opened.WhyNot)}\n{read}";
        }
        catch (PhotoFailedException failure)
        {
            return Words.TellFailure(failure);
        }
    }
}

using Nagwag.Packs.Watch.People;
using Nagwag.Packs.Watch.Photos.Describing.Checking;
using Nagwag.Packs.Watch.Photos.Showing;
using Nagwag.Packs.Watch.Photos.Showing.Marked;
using Nagwag.Packs.Watch.Reading;

namespace Nagwag.Packs.Watch.Photos.Describing;

/// <summary>Makes the tools for a photo the person asks for, each with a reader and what checks that one.</summary>
/// <param name="photographer">What takes the picture.</param>
/// <param name="screen">Where the person sees it.</param>
/// <param name="tryTakeReading">Asked before each reading, which uses up what it allows: the program's rule.</param>
/// <param name="people">Numbers the people it lists.</param>
/// <param name="sight">Whether the model sees pictures.</param>
/// <param name="opener">What opens every photo of the chat.</param>
internal sealed class AskedPhotoTools(EyePhotographer photographer, IPhotoScreen screen, Func<bool> tryTakeReading,
    PeopleInThisChat people, PictureSight sight, PhotoOpener opener)
{
    /// <summary>Makes what reads a photo; it gives none while no picture may go to a model.</summary>
    public required Func<PictureReader?> MakeReader { get; init; }

    /// <summary>Makes what checks a reader's people; it gives none without a person finder.</summary>
    public required Func<PictureReader?, IPeopleCheck?> MakeCheck { get; init; }

    /// <summary>The tool that shows a photo, which may be kept for a question.</summary>
    public PhotoTools MakeShowing(bool keepsForQuestion)
    {
        var reader = MakeReader();
        var reading = new PhotoReading(reader, screen, tryTakeReading, people, sight) { Check = MakeCheck(reader) };
        return new PhotoTools(photographer, screen, reading, opener) { KeepForQuestion = keepsForQuestion };
    }

    /// <summary>The tool that says what the camera sees.</summary>
    public ViewTools MakeDescribing()
    {
        var reader = MakeReader();
        return new ViewTools(photographer, screen, reader, tryTakeReading, people, sight, opener)
        {
            Check = MakeCheck(reader)
        };
    }
}

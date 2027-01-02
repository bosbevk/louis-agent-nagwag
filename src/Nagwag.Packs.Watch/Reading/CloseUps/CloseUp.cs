using LouisAgent.Abstractions.Messages;
using Nagwag.Packs.Watch.Messages.CloseUps;
using Nagwag.Packs.Watch.Messages.CloseUps.Holes;

namespace Nagwag.Packs.Watch.Reading.CloseUps;

/// <summary>One place of a photo, cut out for a model to judge by itself, with what a detector guesses it is.</summary>
/// <param name="Picture">The cut.</param>
/// <param name="Kind">What the detector takes it for, in its own fixed word.</param>
/// <param name="Percent">How sure it is.</param>
/// <param name="Across">How far from the left of the photo the middle of it is, in percent.</param>
/// <param name="Down">How far from the top, in percent.</param>
/// <param name="Photo">The number of the photo it was cut from, where a question has several.</param>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md">the framework's ADR 0040: records for values, classes for things</seealso>
public sealed record CloseUp(PictureToRead Picture, string Kind, int Percent, int Across, int Down, long? Photo = null)
{
    /// <summary>What stands before it, with its number in the question.</summary>
    public string Tell(int number)
    {
        var from = "";
        if (Photo is { } photo)
        {
            var source = new FromPhotoHoles(photo);
            from = MessageText.Format(CloseUpMessage.FromPhoto, source);
        }

        var told = new CloseUpHoles(number, from, Kind, Percent, Across, Down);
        return CloseUpWords.OnOneLine(MessageText.Format(CloseUpMessage.CloseUp, told));
    }
}

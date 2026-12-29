using System.Net.Mime;
using LouisAgent.Abstractions.Messages;
using Microsoft.Extensions.AI;
using Nagwag.Packs.Watch.Marks.Scales;
using Nagwag.Packs.Watch.Messages.Marks;
using Nagwag.Packs.Watch.Messages.Marks.Holes.Asking;
using Nagwag.Packs.Watch.Messages.Reader;
using Nagwag.Packs.Watch.Reading.Failures;
using Nagwag.Pictures.Cutting;
using Nagwag.Pictures.Opening;

namespace Nagwag.Packs.Watch.Reading.First;

/// <summary>
/// What we send a model for a first sight: our own few words, a small copy of one picture without its strip, and the
/// form. It has no tools, and asks for no thinking, since a quick answer is all it is for.
/// </summary>
internal static class FirstRequest
{
    /// <summary>The request for this small copy.</summary>
    /// <param name="small">The copy.</param>
    /// <param name="limits">How much may be answered.</param>
    /// <param name="effort">How much thinking is asked for.</param>
    /// <param name="seen">How the model counts places in the copy; none when it is asked for no boxes.</param>
    public static ReadingRequest Build(PictureToRead small, ReadingLimits limits, ReasoningEffort effort,
        PlaceScale? seen)
    {
        var words = MessageText.Format(ReaderMessage.FirstSight);
        if (seen is not null)
        {
            var boxes = new FirstBoxesHoles(seen.TellCounting(), FirstForm.MostBoxes);
            words = $"{words}\n{MessageText.Format(MarkMessage.FirstBoxes, boxes)}";
        }

        var system = new ChatMessage(ChatRole.System, words);
        var user = new ChatMessage(ChatRole.User, [new DataContent(small.Jpeg, MediaTypeNames.Image.Jpeg)]);
        var options = new ChatOptions
        {
            MaxOutputTokens = limits.AnswerTokens,
            ResponseFormat = FirstForm.FormatFor(givesPlaces: seen is not null),
            Reasoning = new ReasoningOptions { Effort = effort }
        };
        return new ReadingRequest([system, user], options);
    }

    /// <summary>The photo above its strip, no longer on its longest side than this.</summary>
    public static PictureToRead SmallCopyOf(PictureToRead picture, int side)
    {
        if (PictureSize.TryRead(picture.Jpeg.Span) is not { } size || size.Height <= picture.StripRows)
            throw new ReadingFailedException(ReadingFailure.ModelFailed);

        var photo = new PictureBox(0, 0, size.Width, size.Height - picture.StripRows);
        var small = PictureCutter.Cut(picture.Jpeg.ToArray(), picture.StripRows, new CutOrder(photo, side));
        return new PictureToRead(small.Jpeg, Strip: null);
    }
}

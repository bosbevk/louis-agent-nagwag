using System.Net.Mime;
using LouisAgent.Abstractions.Messages;
using Microsoft.Extensions.AI;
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
    /// <summary>The request for this picture.</summary>
    public static ReadingRequest Build(PictureToRead picture, ReadingLimits limits, ReasoningEffort effort)
    {
        var system = new ChatMessage(ChatRole.System, MessageText.Format(ReaderMessage.FirstSight));
        var small = SmallCopyOf(picture, limits.FirstSide);
        var user = new ChatMessage(ChatRole.User, [new DataContent(small, MediaTypeNames.Image.Jpeg)]);
        var options = new ChatOptions
        {
            MaxOutputTokens = limits.AnswerTokens,
            ResponseFormat = FirstForm.Format,
            Reasoning = new ReasoningOptions { Effort = effort }
        };
        return new ReadingRequest([system, user], options);
    }

    /// <summary>The photo above its strip, no longer on its longest side than this.</summary>
    private static byte[] SmallCopyOf(PictureToRead picture, int side)
    {
        if (PictureSize.TryRead(picture.Jpeg.Span) is not { } size || size.Height <= picture.StripRows)
            throw new ReadingFailedException(ReadingFailure.ModelFailed);

        var photo = new PictureBox(0, 0, size.Width, size.Height - picture.StripRows);
        return PictureCutter.Cut(picture.Jpeg.ToArray(), picture.StripRows, new CutOrder(photo, side)).Jpeg;
    }
}

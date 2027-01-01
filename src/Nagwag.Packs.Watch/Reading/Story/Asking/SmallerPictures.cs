using Nagwag.Packs.Watch.Reading.Failures;
using Nagwag.Packs.Watch.Reading.First;
using Nagwag.Pictures.Opening;

namespace Nagwag.Packs.Watch.Reading.Story.Asking;

/// <summary>Makes the pictures of a look smaller, so a model has read them sooner.</summary>
internal static class SmallerPictures
{
    /// <summary>The same question with each picture no longer than this on its longest side.</summary>
    public static StoryQuestion MakeSmaller(StoryQuestion question, int side) => question with
    {
        Pictures = [.. question.Pictures.Select(one => one with { Picture = MakeSmaller(one.Picture, side) })]
    };

    /// <summary>The picture no longer than this; as it is without a size.</summary>
    public static PictureToRead Fit(PictureToRead picture, int? longest) =>
        longest is { } side ? MakeSmaller(picture, side) : picture;

    /// <summary>A small copy without its strip, or the picture as it is when it already fits or none can be made.
    /// </summary>
    public static PictureToRead MakeSmaller(PictureToRead picture, int side)
    {
        if (PictureSize.TryRead(picture.Jpeg.Span) is not { } size ||
            Math.Max(size.Width, size.Height - picture.StripRows) <= side)
            return picture;

        try
        {
            return FirstRequest.SmallCopyOf(picture, side);
        }
        catch (Exception failure) when (failure is ReadingFailedException or PictureRefusedException)
        {
            // A slow look is better than none.
            return picture;
        }
    }
}

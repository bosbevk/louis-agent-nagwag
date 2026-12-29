using LouisAgent.Abstractions.Messages;
using Nagwag.Packs.Watch.Marks.Scales;
using Nagwag.Packs.Watch.Messages.Marks;
using Nagwag.Packs.Watch.Messages.Marks.Holes.Asking;

namespace Nagwag.Packs.Watch.Marks.Checking;

/// <summary>
/// The size a model really sees of the picture it was sent. The places it gives are in those pixels, counted over the
/// whole picture, a strip below the photo with it.
/// </summary>
/// <param name="Width">Its width in pixels.</param>
/// <param name="Height">Its height in pixels.</param>
/// <param name="PhotoRows">
/// How many of those rows, from the top, are the photo itself; not a whole number when the picture was made smaller.
/// </param>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0123-ask-the-type.md">the framework's ADR 0123: ask the type</seealso>
public sealed record SeenSize(int Width, int Height, double PhotoRows) : PlaceScale
{
    /// <summary>The side of the square of pixels that costs a model one picture token.</summary>
    private const int Patch = 28;

    /// <summary>How many pixels past the photo's own edge a place may say and still mean that edge.</summary>
    private const int FurthestPast = 28;

    /// <inheritdoc />
    protected override double PhotoAcross => Width;

    /// <inheritdoc />
    protected override double PhotoDown => PhotoRows;

    /// <inheritdoc />
    protected override double ShortestPlace => 28;

    /// <inheritdoc />
    protected override double Lowest => -FurthestPast;

    /// <inheritdoc />
    protected override double FurthestAcross => Width + FurthestPast;

    /// <inheritdoc />
    protected override double FurthestDown => PhotoRows + FurthestPast;

    /// <inheritdoc />
    public override string TellCounting() => MessageText.Format(MarkMessage.InPixels, new SizeHoles(Width, Height));

    /// <summary>What a model with these limits sees of a picture sent to it.</summary>
    /// <param name="width">The width of the picture as sent.</param>
    /// <param name="height">The height of the picture as sent, a strip with it.</param>
    /// <param name="photoRows">The rows of it that are the photo itself; all of them when it has no strip.</param>
    /// <param name="limits">How large a picture the model sees whole.</param>
    public static SeenSize Of(int width, int height, int photoRows, SeenLimits limits)
    {
        var (across, down) = FindSize(width, height, limits);
        return new SeenSize(across, down, (double)photoRows * down / height);
    }

    /// <summary>The picture itself when it fits the limits, and else the largest of its shape that does.</summary>
    private static (int Width, int Height) FindSize(int width, int height, SeenLimits limits)
    {
        if (Fits(width, height, limits)) return (width, height);
        if (height > width)
        {
            var turned = FindSize(height, width, limits);
            return (turned.Height, turned.Width);
        }

        var shape = (double)width / height;
        var fits = 1;
        var tooLong = width;
        while (fits + 1 < tooLong)
        {
            var middle = (fits + tooLong) / 2;
            if (Fits(middle, FindShorter(middle, shape), limits)) fits = middle;
            else tooLong = middle;
        }

        return (fits, FindShorter(fits, shape));
    }

    /// <summary>Whether a model sees a picture of this size whole.</summary>
    private static bool Fits(int width, int height, SeenLimits limits)
    {
        var across = CountPatches(width);
        var down = CountPatches(height);
        return across * Patch <= limits.LongestSide && down * Patch <= limits.LongestSide &&
            (long)across * down <= limits.MostTokens;
    }

    /// <summary>How many squares it takes to cover this many pixels.</summary>
    private static int CountPatches(int pixels) => (pixels + Patch - 1) / Patch;

    /// <summary>The shorter side beside this longer one, a half going to the even number, as the model's maker does.
    /// </summary>
    private static int FindShorter(int longer, double shape) =>
        Math.Max((int)Math.Round(longer / shape, MidpointRounding.ToEven), 1);
}

using System.ComponentModel;
using System.Text.Json.Serialization;
using LouisAgent.Abstractions.Messages;
using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Devices.Service.Messages.AdjustedPicture;
using Nagwag.Devices.Service.Messages.AdjustedPicture.Holes.Framing;

namespace Nagwag.Devices.Service.Tools.Adjusting;

/// <summary>A part of the whole view, as a caller asks for it: the part to show, or the part to focus on.</summary>
internal sealed record PartArguments(
    [property: JsonRequired]
    [property: Description("Where it starts, from 0 at the view's left edge to 1 at its right.")]
    double Left,
    [property: JsonRequired]
    [property: Description("Where it starts, from 0 at the view's top edge to 1 at its bottom.")]
    double Top,
    [property: JsonRequired]
    [property: Description("""
        How wide it is, as a share of the view's width. left and width together are at most 1.
        """)]
    double Width,
    [property: JsonRequired]
    [property: Description("""
        How high it is, as a share of the view's height. top and height together are at most 1.
        """)]
    double Height)
{
    /// <summary>
    /// Why the part of this name can't be used, when it reaches outside the view or has a side shorter than this, or
    /// nothing.
    /// </summary>
    public string? FindMistake(string path, double leastSide)
    {
        if (!LiesInTheView())
        {
            var outside = new PartOutsideViewHoles(path);
            return MessageText.Format(AdjustedPictureToolMessage.PartOutsideView, outside);
        }

        if (Math.Min(Width, Height) >= leastSide)
            return null;

        var tooSmall = new PartTooSmallHoles(path, leastSide, Width, Height);
        return MessageText.Format(AdjustedPictureToolMessage.PartTooSmall, tooSmall);
    }

    /// <summary>The same part as the camera takes it, once nothing is wrong with it.</summary>
    public ViewArea ToArea() => new(Left, Top, Width, Height);

    /// <summary>Whether each value is a share and neither sum reaches past the view's edge.</summary>
    private bool LiesInTheView() =>
        new[] { Left, Top, Width, Height, Left + Width, Top + Height }.All(share => share is >= 0 and <= 1);
}

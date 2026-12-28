using System.ComponentModel;
using LouisAgent.Abstractions.Messages;
using Nagwag.Devices.Contract.Camera.Pictures.Settings;
using Nagwag.Devices.Service.Messages.AdjustedPicture;
using Nagwag.Devices.Service.Messages.AdjustedPicture.Holes.Framing;
using Nagwag.Devices.Service.Messages.AdjustedPicture.Holes.Limits;
using Nagwag.Devices.Service.Tools.Adjusting.Reading;

namespace Nagwag.Devices.Service.Tools.Adjusting;

/// <summary>What part of the view one picture shows and how wide it comes, as a caller asks for it.</summary>
internal sealed record FramingArguments
{
    /// <summary>The part to show.</summary>
    [Description("""
        The part to show, as shares of the whole view, never of an earlier picture's part. Left out, the whole view.
        """)]
    public PartArguments? Area { get; init; }

    /// <summary>How wide the picture comes, in pixels.</summary>
    [Description("""
        How wide the picture comes, in pixels, a multiple of 16. The height follows from the part's shape. Wider than
        the part's real pixels only enlarges it and adds no detail. Left out, the part's real pixels, or as many as are
        allowed.
        """)]
    public int? Width { get; init; }

    /// <summary>Which of these is past its limit, or nothing.</summary>
    public string? FindMistake(string path)
    {
        var area = ArgumentForm.PathOf(path, ArgumentForm.NameOf(nameof(Area)));
        if (Area?.FindMistake(area, PictureLimits.SmallestPartSide) is { } mistake)
            return mistake;

        if (Width is < PictureLimits.NarrowestPicture or > PictureLimits.WidestPicture)
        {
            var pastLimit = new WidthPastLimitHoles(
                Width.Value, PictureLimits.NarrowestPicture, PictureLimits.WidestPicture);
            return MessageText.Format(AdjustedPictureToolMessage.WidthPastLimit, pastLimit);
        }

        if (Width is { } width && width % PictureLimits.BlockSide != 0)
        {
            var notInBlocks = WidthNotInBlocksHoles.HolesOf(width, PictureLimits.BlockSide);
            return MessageText.Format(AdjustedPictureToolMessage.WidthNotInBlocks, notInBlocks);
        }

        var height = ToFraming().WorkOutSize().Height;
        if (height < PictureLimits.LowestPicture)
        {
            var tooLow = new PictureTooLowHoles(height, PictureLimits.LowestPicture);
            return MessageText.Format(AdjustedPictureToolMessage.PictureTooLow, tooLow);
        }

        if (height <= PictureLimits.HighestPicture)
            return null;

        var tooHigh = new PictureTooHighHoles(height, PictureLimits.HighestPicture);
        return MessageText.Format(AdjustedPictureToolMessage.PictureTooHigh, tooHigh);
    }

    /// <summary>The framing asked for, once nothing is wrong with it.</summary>
    public PictureFraming ToFraming() =>
        new()
        {
            Area = Area?.ToArea(),
            Width = Width
        };
}

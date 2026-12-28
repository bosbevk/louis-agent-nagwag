using System.ComponentModel;
using LouisAgent.Abstractions.Messages;
using Nagwag.Devices.Contract.Camera.Pictures.Settings;
using Nagwag.Devices.Service.Messages.AdjustedPicture;
using Nagwag.Devices.Service.Messages.AdjustedPicture.Holes.Limits;

namespace Nagwag.Devices.Service.Tools.Adjusting;

/// <summary>How one picture is finished, as a caller asks for it.</summary>
internal sealed record FinishArguments
{
    /// <summary>How much the edges are sharpened.</summary>
    [Description("""
        How much edges are sharpened: 0 is not at all and 1 is usual. More makes edges stand out and adds no detail.
        """)]
    public double? Sharpness { get; init; }

    /// <summary>Why this can't be asked for, or nothing.</summary>
    public string? FindMistake()
    {
        if (Sharpness is not { } sharpness ||
            sharpness is >= PictureLimits.LeastSharpness and <= PictureLimits.MostSharpness)
            return null;

        var pastLimit = new SharpnessPastLimitHoles(
            sharpness, PictureLimits.LeastSharpness, PictureLimits.MostSharpness);
        return MessageText.Format(AdjustedPictureToolMessage.SharpnessPastLimit, pastLimit);
    }

    /// <summary>The finish asked for; left out, as usual.</summary>
    public PictureFinish ToFinish() =>
        Sharpness is { } sharpness ? new PictureFinish { Sharpness = sharpness } : new PictureFinish();
}

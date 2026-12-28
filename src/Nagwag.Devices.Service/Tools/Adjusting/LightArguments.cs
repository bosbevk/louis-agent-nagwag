using System.ComponentModel;
using LouisAgent.Abstractions.Messages;
using Nagwag.Devices.Contract.Camera.Pictures.Settings;
using Nagwag.Devices.Service.Messages.AdjustedPicture;
using Nagwag.Devices.Service.Messages.AdjustedPicture.Holes.Limits;

namespace Nagwag.Devices.Service.Tools.Adjusting;

/// <summary>How light one picture is, as a caller asks for it.</summary>
internal sealed record LightArguments
{
    /// <summary>How much lighter or darker, in exposure steps.</summary>
    [Description("""
        How much lighter, above 0, or darker, below 0. Each whole step is double or half the light. It changes only the
        picture and lights no lamp.
        """)]
    public double? Ev { get; init; }

    /// <summary>Why this can't be asked for, or nothing.</summary>
    public string? FindMistake()
    {
        if (Ev is not { } ev || ev is >= PictureLimits.LeastEv and <= PictureLimits.MostEv)
            return null;

        var pastLimit = new LightPastLimitHoles(ev, PictureLimits.LeastEv, PictureLimits.MostEv);
        return MessageText.Format(AdjustedPictureToolMessage.LightPastLimit, pastLimit);
    }

    /// <summary>The light asked for; left out, as the camera judges.</summary>
    public PictureLight ToLight() => Ev is { } ev ? new PictureLight { Ev = ev } : new PictureLight();
}

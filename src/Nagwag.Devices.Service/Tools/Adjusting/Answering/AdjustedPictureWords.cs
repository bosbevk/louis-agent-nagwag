using LouisAgent.Abstractions.Messages;
using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Devices.Contract.Camera.Pictures.Reported;
using Nagwag.Devices.Service.Messages.AdjustedPicture;
using Nagwag.Devices.Service.Messages.AdjustedPicture.Holes.Answers;

namespace Nagwag.Devices.Service.Tools.Adjusting.Answering;

/// <summary>
/// Says in words how a picture with settings of its own came out: its focus, the part it shows and its real pixels, by
/// the camera's own word and never by what was asked for.
/// </summary>
internal static class AdjustedPictureWords
{
    /// <summary>What stands between two sentences.</summary>
    private const string SentenceSeparator = " ";

    /// <summary>Under this many dioptres the lens is as good as far away, and a number would say too much.</summary>
    private const double FarBelowDioptres = 0.1;

    /// <summary>What the camera says of this picture, which was asked for with this focus.</summary>
    public static string Describe(PictureReading reading, PictureFocus asked) =>
        string.Join(SentenceSeparator, DescribeFocus(reading, asked), DescribeShown(reading.Framing.Shown),
            DescribePixels(reading.Framing), MessageText.Template(AdjustedPictureToolMessage.SettingsOfItsOwn));

    /// <summary>What came of the focus. What was asked only tells a lens sent somewhere from one left alone.</summary>
    private static string DescribeFocus(PictureReading reading, PictureFocus asked) =>
        (reading.Focus, reading.LensDioptres, asked) switch
        {
            (FocusResult.Found, { } dioptres, _) => SayDistance(AdjustedPictureToolMessage.FocusFound, dioptres),
            (FocusResult.Found, null, _) => MessageText.Template(AdjustedPictureToolMessage.FocusFoundNoDistance),
            (FocusResult.NotFound, _, _) => MessageText.Template(AdjustedPictureToolMessage.FocusNotFound),
            (FocusResult.NotSaid, _, _) => MessageText.Template(AdjustedPictureToolMessage.FocusNotSaid),
            (FocusResult.Held, { } dioptres, PictureFocus.AtDistance) =>
                SayDistance(AdjustedPictureToolMessage.LensSet, dioptres),
            (FocusResult.Held, null, PictureFocus.AtDistance) =>
                MessageText.Template(AdjustedPictureToolMessage.LensSetNoDistance),
            (FocusResult.Held, _, _) => MessageText.Template(AdjustedPictureToolMessage.LensHeld),
            _ => throw new ArgumentOutOfRangeException(nameof(reading), reading, null)
        };

    /// <summary>One of the sentences that hold where the lens went, with that in it.</summary>
    private static string SayDistance(AdjustedPictureToolMessage sentence, double dioptres)
    {
        var distance = new DistanceHoles(WriteDistance(dioptres));
        return MessageText.Format(sentence, distance);
    }

    /// <summary>Where the lens went: far away, or about so many metres.</summary>
    private static string WriteDistance(double dioptres)
    {
        if (dioptres < FarBelowDioptres)
            return MessageText.Template(AdjustedPictureToolMessage.DistanceFar);

        var inMetres = new DistanceInMetresHoles(DistanceInMetresHoles.WriteMetres(dioptres));
        return MessageText.Format(AdjustedPictureToolMessage.DistanceInMetres, inMetres);
    }

    /// <summary>How much of the view the picture shows.</summary>
    private static string DescribeShown(ViewArea? shown)
    {
        if (shown is null)
            return MessageText.Template(AdjustedPictureToolMessage.ShownNotKnown);
        if (shown is { Left: 0, Top: 0, Width: 1, Height: 1 })
            return MessageText.Template(AdjustedPictureToolMessage.ShowsAll);

        var part = ShowsPartHoles.HolesOf(shown);
        return MessageText.Format(AdjustedPictureToolMessage.ShowsPart, part);
    }

    /// <summary>How many of the picture's pixels are the sensor's own.</summary>
    private static string DescribePixels(FramingReading framing)
    {
        if (framing is not { Size: { } size, RealPixels: { } real })
            return MessageText.Template(AdjustedPictureToolMessage.PixelsNotKnown);

        if (size.Width > real.Width || size.Height > real.Height)
        {
            var enlarged = new PixelsEnlargedHoles(size.Width, size.Height, real.Width, real.Height);
            return MessageText.Format(AdjustedPictureToolMessage.PixelsEnlarged, enlarged);
        }

        var allReal = new PixelsAllRealHoles(size.Width, size.Height);
        return MessageText.Format(AdjustedPictureToolMessage.PixelsAllReal, allReal);
    }
}

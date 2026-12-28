using Nagwag.Devices.Contract.Camera.Pictures;

namespace Nagwag.Devices.Service.Messages.AdjustedPicture.Holes.Answers;

/// <summary>The part of the view a picture shows, its size and where it starts, in whole percents.</summary>
public sealed record ShowsPartHoles(int WidthPercent, int HeightPercent, int LeftPercent, int TopPercent)
{
    /// <summary>The holes of this part.</summary>
    public static ShowsPartHoles HolesOf(ViewArea shown) =>
        new(ToPercent(shown.Width), ToPercent(shown.Height), ToPercent(shown.Left), ToPercent(shown.Top));

    /// <summary>A share of the view as the nearest whole percent.</summary>
    private static int ToPercent(double share) => (int)Math.Round(share * 100, MidpointRounding.AwayFromZero);
}

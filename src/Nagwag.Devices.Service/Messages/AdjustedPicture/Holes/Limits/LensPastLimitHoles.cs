using System.Globalization;
using Nagwag.Devices.Contract.Camera.Pictures;

namespace Nagwag.Devices.Service.Messages.AdjustedPicture.Holes.Limits;

/// <summary>
/// A distance the lens can't be sent to: the dioptres asked for, the least and the most, and the most as metres.
/// </summary>
public sealed record LensPastLimitHoles(double Dioptres, double Least, double Most, string NearestMetres)
{
    /// <summary>Two figures, since a lens's distance is never known better.</summary>
    private const string TwoFigures = "G2";

    /// <summary>The holes of this distance, asked of a lens with this reach.</summary>
    public static LensPastLimitHoles HolesOf(double dioptres, LensReach reach)
    {
        var nearest = (1 / reach.NearestDioptres).ToString(TwoFigures, CultureInfo.InvariantCulture);
        return new LensPastLimitHoles(dioptres, 0, reach.NearestDioptres, nearest);
    }
}

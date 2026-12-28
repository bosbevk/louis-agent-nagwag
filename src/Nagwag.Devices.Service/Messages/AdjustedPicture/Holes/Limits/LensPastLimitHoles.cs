using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Devices.Service.Messages.AdjustedPicture.Holes.Answers;

namespace Nagwag.Devices.Service.Messages.AdjustedPicture.Holes.Limits;

/// <summary>
/// A distance the lens can't be sent to: the dioptres asked for, the least and the most, and the most as metres.
/// </summary>
public sealed record LensPastLimitHoles(double Dioptres, double Least, double Most, string NearestMetres)
{
    /// <summary>The holes of this distance, asked of a lens with this reach.</summary>
    public static LensPastLimitHoles HolesOf(double dioptres, LensReach reach)
    {
        var nearest = DistanceInMetresHoles.WriteMetres(reach.NearestDioptres);
        return new LensPastLimitHoles(dioptres, 0, reach.NearestDioptres, nearest);
    }
}

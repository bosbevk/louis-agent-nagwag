using System.Globalization;

namespace Nagwag.Devices.Service.Messages.AdjustedPicture.Holes.Answers;

/// <summary>A distance the lens was sent to, in metres.</summary>
public sealed record DistanceInMetresHoles(string Metres)
{
    /// <summary>Two figures, since a lens's distance is never known better.</summary>
    private const string TwoFigures = "G2";

    /// <summary>This many dioptres as metres. None at all is far away, which has no number.</summary>
    internal static string WriteMetres(double dioptres) =>
        (1 / dioptres).ToString(TwoFigures, CultureInfo.InvariantCulture);
}

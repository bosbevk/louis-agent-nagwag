using System.Globalization;
using LouisAgent.Abstractions.Messages;
using Nagwag.Devices.Drivers.Camera.Notes;
using Nagwag.Devices.Service.Messages.Camera;
using Nagwag.Devices.Service.Messages.Camera.Holes.Notes.Openings;

namespace Nagwag.Devices.Service.Camera.Openings;

/// <summary>The log's line about one opening of the camera, by how far it came.</summary>
internal static class OpeningLine
{
    /// <summary>ISO 8601 in UTC to the millisecond, since an opening is judged by tenths of a second.</summary>
    private const string Iso8601Utc = "yyyy-MM-dd'T'HH:mm:ss.fff'Z'";

    /// <summary>
    /// When it began, and the seconds to its first picture and to settled light, as far as those came.
    /// </summary>
    public static string Tell(CameraOpening opening)
    {
        var began = opening.BeganAt.UtcDateTime.ToString(Iso8601Utc, CultureInfo.InvariantCulture);
        switch (opening)
        {
            case { FirstPicture: { } first, LightSettled: { } settled }:
                var opened = new CameraOpenedHoles(began, InSeconds(first), InSeconds(settled));
                return MessageText.Format(CameraMessage.CameraOpened, opened);
            case { FirstPicture: { } first }:
                var unsettled = new CameraOpenedUnsettledHoles(began, InSeconds(first));
                return MessageText.Format(CameraMessage.CameraOpenedUnsettled, unsettled);
            default:
                var inVain = new CameraOpenedInVainHoles(began);
                return MessageText.Format(CameraMessage.CameraOpenedInVain, inVain);
        }
    }

    /// <summary>This time in seconds, to the hundredth.</summary>
    private static string InSeconds(TimeSpan time) => time.TotalSeconds.ToString("0.00", CultureInfo.InvariantCulture);
}

using Microsoft.Extensions.Options;
using Nagwag.Devices.Service.Settings;
using Nagwag.Devices.Service.Settings.Feed;

namespace Nagwag.Devices.Service.Camera.Trials;

/// <summary>
/// How long a trial of the camera may take, and nothing else: a whole opening for a camera that can stay open, and a
/// photo's time for any other.
/// </summary>
internal sealed class TrialDeadline(
    bool canStayOpen,
    IOptions<CameraOptions> photos,
    IOptions<CameraFeedOptions> openings)
{
    /// <summary>The longest a trial may take, by the settings.</summary>
    // Read only when it is asked for, since the settings are checked against the camera, which is made first.
    public TimeSpan Longest => canStayOpen ? openings.Value.OpeningDeadline : photos.Value.CaptureDeadline;
}

using Nagwag.Devices.Drivers.Camera.Hardware;
using Nagwag.Devices.Drivers.Camera.Hardware.Feed;

namespace Nagwag.Devices.Drivers.Camera.Feed.State;

/// <summary>
/// A picture of the open camera with the still it is for whoever gets it, whose time was worked out as it came.
/// </summary>
internal sealed record ArrivedPicture(FeedPicture Picture, CameraStill Still)
{
    /// <summary>Whom it is for.</summary>
    public PictureFit Fit { get; init; }
}

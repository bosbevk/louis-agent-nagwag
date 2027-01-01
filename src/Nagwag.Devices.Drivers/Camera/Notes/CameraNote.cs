using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Drivers.Camera.Hardware;

namespace Nagwag.Devices.Drivers.Camera.Notes;

/// <summary>
/// One thing the camera's driver found about one of its parts. A failed still and a lost camera carry the port's
/// failure, a round that broke carries what broke it, and a sensor time outside the call carries that time.
/// </summary>
public sealed record CameraNote(
    DevicePart Part,
    CameraFinding Finding,
    CaptureFailedException? Failure = null,
    DateTimeOffset? SensorTimeUtc = null)
{
    /// <summary>How an opening went; none for any other finding.</summary>
    public CameraOpening? Opening { get; init; }
}

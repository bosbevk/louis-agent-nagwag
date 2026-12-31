using Nagwag.Devices.Drivers.Camera.Hardware.Feed;
using Nagwag.Devices.Drivers.Camera.Heat;

namespace Nagwag.Devices.Drivers.Tests.Camera.Heat.Sharing;

/// <summary>The open camera's port, which keeps how long the heat says the camera has rested as it is opened.</summary>
internal sealed class RestSeeingFeedPort(ICameraFeedPort port, CameraHeat heat, List<TimeSpan?> seen) : ICameraFeedPort
{
    /// <inheritdoc />
    public bool HoldsAChild => port.HoldsAChild;

    /// <inheritdoc />
    public Task EnsureVacantAsync(CancellationToken cancellationToken) => port.EnsureVacantAsync(cancellationToken);

    /// <inheritdoc />
    public Task<ICameraFeed> OpenAsync(CancellationToken cancellationToken)
    {
        seen.Add(heat.RestNow());
        return port.OpenAsync(cancellationToken);
    }
}

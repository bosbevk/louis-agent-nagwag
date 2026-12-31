using Nagwag.Devices.Drivers.Camera.Hardware.Feed;

namespace Nagwag.Devices.Service.Tests.Camera.Asking.CaughtCases.Open;

/// <summary>A caught case, never made: it holds nothing but an open camera's pictures.</summary>
internal sealed class ReadsAnOpenCamera(ICameraFeed feed)
{
    /// <summary>The pictures it could take for itself.</summary>
    public ICameraFeed Feed { get; } = feed;
}

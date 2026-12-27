using Nagwag.Devices.Contract.Camera;

namespace Nagwag.Devices.Service.Tests.Camera.Asking.CaughtCases;

/// <summary>A caught case, never made: it is made with nothing, and is given a camera later.</summary>
internal sealed class KeepsACamera
{
    /// <summary>The camera, once somebody gave it.</summary>
    public ICamera? Camera { get; set; }
}

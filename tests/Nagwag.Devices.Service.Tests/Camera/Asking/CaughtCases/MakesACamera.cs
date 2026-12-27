using Nagwag.Devices.Contract.Camera;

namespace Nagwag.Devices.Service.Tests.Camera.Asking.CaughtCases;

/// <summary>A caught case, never made: it holds no camera, only a function that gives one.</summary>
internal sealed class MakesACamera
{
    /// <summary>What gives the camera, once somebody set it.</summary>
    public Func<ICamera>? Make { get; set; }
}

using Nagwag.Devices.Contract.Aim;
using Nagwag.Devices.Contract.Camera;

namespace Nagwag.Devices.Service.Tests.Camera.Asking.CaughtCases;

/// <summary>A caught case, never run: only a lambda of its keeps the camera it was handed.</summary>
internal static class KeepsACameraInALambda
{
    /// <summary>A question that can be asked of this camera later.</summary>
    public static Func<AimAngles> AskLater(ICamera camera) => () => camera.Aim;
}

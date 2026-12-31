using Nagwag.Devices.Contract.Camera.Open;

namespace Nagwag.Devices.Service.Tests.Camera.Asking.CaughtCases.Open;

/// <summary>A caught case, never made: it may hold a camera open and nothing else.</summary>
internal sealed class OpensTheCamera(IStaysOpen camera)
{
    /// <summary>Whether it could open the camera.</summary>
    public bool CanOpen => camera.CanStayOpen;
}

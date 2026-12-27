using Nagwag.Devices.Service.Camera;

namespace Nagwag.Devices.Service.Tests.Camera.Asking.CaughtCases;

/// <summary>A caught case, never made: it takes the pictures to be made with, and keeps nothing.</summary>
internal sealed class TakesOnlyPictures
{
    /// <summary>Asks for the pictures and lets them go again.</summary>
    public TakesOnlyPictures(CameraPictures pictures) => ArgumentNullException.ThrowIfNull(pictures);
}

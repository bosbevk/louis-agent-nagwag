using Nagwag.Devices.Contract.Camera.Pictures.Reported;

namespace Nagwag.Devices.Contract.Testing.Camera.Rigs;

/// <summary>
/// A focus rig whose test also says what the camera tells of each picture's light and framing, which no real sensor
/// can be told.
/// </summary>
public interface ICameraFramingRig : ICameraFocusRig
{
    /// <summary>Makes every picture from now on carry this reading of its light.</summary>
    void SetLight(LightReading light);

    /// <summary>Makes every picture from now on say nothing of how it was framed.</summary>
    void SayNothingOfFraming();
}

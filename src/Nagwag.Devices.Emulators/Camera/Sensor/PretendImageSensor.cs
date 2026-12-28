using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Devices.Contract.Camera.Pictures.Reported;

namespace Nagwag.Devices.Emulators.Camera.Sensor;

/// <summary>
/// The image sensor of a pretend camera, which says of each picture how it was framed and what light it had. Every
/// picture was exposed 20 ms at a gain of 2 until a test says otherwise.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0001-three-standing-rules.md">decision record 0001: every device tool has a pretend twin, built first</seealso>
public sealed class PretendImageSensor
{
    private readonly Lock _gate = new();
    private LightReading _light = new(TimeSpan.FromMilliseconds(20), 2);
    private bool _saysItsFraming = true;

    /// <summary>Makes every picture from now on carry this reading of its light.</summary>
    public void SetLight(LightReading light)
    {
        lock (_gate)
            _light = light;
    }

    /// <summary>Makes every picture from now on say nothing of how it was framed.</summary>
    public void SayNothingOfFraming()
    {
        lock (_gate)
            _saysItsFraming = false;
    }

    /// <summary>What the camera says of a picture asked for like this, beside what its lens says.</summary>
    internal PictureReading AddTo(PictureReading fromTheLens, PictureRequest request)
    {
        lock (_gate)
            return fromTheLens with
            {
                Framing = _saysItsFraming ? request.Framing.WorkOutReading() : FramingReading.NotSaid,
                Light = _light
            };
    }
}

namespace Nagwag.Devices.Contract.Camera;

/// <summary>
/// A camera that turns left and right: the pretend one, and later the real one's driver. It turns where it is told;
/// whether an angle is allowed is checked before it is asked.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
public interface ICameraPan
{
    /// <summary>The angle the camera faces, in degrees: 0 is straight ahead, negative is left.</summary>
    int Degrees { get; }

    /// <summary>How far the camera can turn at all. It refuses to turn past this itself, whoever asks.</summary>
    PanLimits Reach { get; }

    /// <summary>Turns the camera to face an angle. A real camera takes time to turn, so the caller waits.</summary>
    Task PanToAsync(int degrees, CancellationToken cancellationToken);
}

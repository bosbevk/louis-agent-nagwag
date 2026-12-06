namespace Nagwag.Devices.Contract.Aim;

/// <summary>
/// A mount that turns what it carries left and right: the pretend one, and later a real one's driver. It refuses on
/// its own to turn past its reach, whatever was checked before it was asked.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
public interface IPanMount
{
    /// <summary>The angle the mount faces, in degrees: 0 is straight ahead, negative is left.</summary>
    int Degrees { get; }

    /// <summary>How far the mount can turn at all. It refuses to turn past this itself, whoever asks.</summary>
    PanLimits Reach { get; }

    /// <summary>
    /// Turns the mount to face an angle, while the caller waits. However it ends, turned, refused or cancelled, it
    /// ends only once the motor has stopped and <see cref="Degrees"/> says where it stopped.
    /// </summary>
    Task PanToAsync(int degrees, CancellationToken cancellationToken);
}

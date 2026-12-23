using Nagwag.Devices.Contract.Health;

namespace Nagwag.Devices.Contract.Aim;

/// <summary>
/// A mount that turns what it carries on two axes, pan and tilt, aimed at both in one call: the pretend one, and later
/// a real one's driver. It refuses on its own to move past its reach, whatever was checked before it was asked, and
/// its head's position is ok only once it knows where its calibrated home is.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
public interface IAimMount : IReportsHealth
{
    /// <summary>
    /// Where the mount last stopped, kept in memory by its driver: reading it never asks the hardware, so it answers
    /// at once, even while a move is under way.
    /// </summary>
    AimAngles Aim { get; }

    /// <summary>How far the mount can move on each axis. It refuses to move past this itself, whoever asks.</summary>
    AimReach Reach { get; }

    /// <summary>
    /// Moves both axes to this aim, while the caller waits; an aim past either axis's reach is refused, and neither
    /// moves. However it ends, turned, refused, cancelled or failed, it ends only once the motor has stopped, and
    /// <see cref="Aim"/> says where it stopped. A driver that can't say where the head stopped throws the head's
    /// <see cref="PartFailedException"/> with <see cref="PartReason.PositionLost"/>. Until it knows again, its health
    /// answers that, or a fault that only a new start ends when it holds one. It refuses every aim with what its health
    /// says and moves neither axis, whoever asks, so a move let in before the head was marked down can't turn a head
    /// nobody can place.
    /// </summary>
    Task AimAtAsync(AimAngles aim, CancellationToken cancellationToken);
}

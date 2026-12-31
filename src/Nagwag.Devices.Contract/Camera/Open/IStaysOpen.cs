using Nagwag.Devices.Contract.Camera.HeldBack;
using Nagwag.Devices.Contract.Time;

namespace Nagwag.Devices.Contract.Camera.Open;

/// <summary>
/// A camera that can be held open, so that one picture comes after another: the pretend one, and the real one's driver.
/// One owner in the Eye's own service holds it, never a caller, and the camera's heat closes it whoever holds it.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
public interface IStaysOpen
{
    /// <summary>Whether it can be held open at all. The answer never changes.</summary>
    bool CanStayOpen { get; }

    /// <summary>
    /// Opens the camera until this moment of its own clock and comes back once its first picture is there; called off
    /// before that, or not there by that moment, it ends as called off and leaves nothing open. A
    /// <see cref="CameraHeldBackException"/> says that its heat keeps it closed, or how long it still rests after it
    /// was last open; one that is held already or can't stay open refuses too.
    /// </summary>
    Task<IOpenCamera> OpenAsync(SteadyMoment until, CancellationToken cancellationToken);
}

using Nagwag.Devices.Contract.Camera;
using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Devices.Drivers.Camera.Heat;

namespace Nagwag.Devices.Drivers.Camera.Hardware;

/// <summary>
/// The camera module as the driver sees it: one call that proves the module and one that takes a still, each handing
/// back a JPEG with what the module said of it. A call that fails throws a <see cref="CaptureFailedException"/> naming
/// its cause, called off or not, and one called off ends only once nothing runs on for it alone: a camera with no heat
/// of its own then gives a whole still all the same, for whoever tells that heat, and one with its own gives none.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
public interface ICameraHardware
{
    /// <summary>
    /// Whether the camera can be kept open between pictures, or takes single stills alone. The answer never changes.
    /// </summary>
    bool CanStayOpen { get; }

    /// <summary>
    /// The camera's heat, when this camera tells it of its programs by itself, as every one that can stay open does, or
    /// none. Whoever drives such a camera asks this very one, never another.
    /// </summary>
    CameraHeat? OwnHeat { get; }

    /// <summary>
    /// Whether a program that couldn't be ended may still hold the camera. It answers at once and starts nothing.
    /// </summary>
    bool HoldsAChild { get; }

    /// <summary>
    /// Why and when a camera that was kept open was lost, until it gives a good picture again, or none. It answers at
    /// once and starts nothing.
    /// </summary>
    CameraLoss? Lost { get; }

    /// <summary>
    /// Looks once whether another camera program is there, and says why nothing may be started beside it, or none. A
    /// program of this camera's own counts too, so whoever asks makes sure that none is running. It starts and ends
    /// nothing, and may hold its caller's thread.
    /// </summary>
    CaptureFailedException? FindAnotherProgram();

    /// <summary>
    /// Whether a single still may be asked for like this. Ask it before the still counts as one, since a refused one
    /// begins nothing; a camera that doesn't say has no limits of its own.
    /// </summary>
    bool Allows(PictureRequest request) => true;

    /// <summary>
    /// Takes one usual still to prove the module, for its start and its trials alone. Where the camera can be kept
    /// open, this opens it and closes it again, unless something else keeps it open. While the heat allows no opening,
    /// and for the cooling photo of a camera that was stopped, it takes a single still instead.
    /// </summary>
    Task<CameraStill> ProveAsync(CancellationToken cancellationToken);

    /// <summary>
    /// Takes one still as it is asked for. A request it can't follow is refused, and a camera taken by something else
    /// may throw a <see cref="CameraBusyException"/>: neither is a failure of the module, and nor is a sensor time or a
    /// lens that is missing or can't be read.
    /// </summary>
    Task<CameraStill> CaptureStillAsync(PictureRequest request, CancellationToken cancellationToken);

    /// <summary>
    /// Closes a camera that can be kept open for good: whoever asks it for anything after is refused, and this comes
    /// back only once its program is gone, or throws a <see cref="CaptureFailedException"/> when it couldn't be ended.
    /// A camera that keeps nothing open does nothing here, and whoever stops it asks nothing of it after.
    /// </summary>
    Task StopAsync();
}

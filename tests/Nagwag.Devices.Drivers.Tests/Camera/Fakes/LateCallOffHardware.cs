using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Devices.Drivers.Camera.Hardware;
using Nagwag.Devices.Drivers.Camera.Heat;
using Nagwag.Devices.Emulators.Camera;

namespace Nagwag.Devices.Drivers.Tests.Camera.Fakes;

/// <summary>
/// Camera hardware whose caller can leave in the very moment its still has come back, too late for the port to see it,
/// so only the driver is left to say that the picture is nobody's.
/// </summary>
internal sealed class LateCallOffHardware(CancellationTokenSource caller) : ICameraHardware
{
    private readonly PretendCameraHardware _hardware = new();

    /// <summary>Whether the caller leaves as the next still comes back.</summary>
    public bool CallerLeaves { get; set; }

    /// <summary>How many stills were started.</summary>
    public int StillsStarted => _hardware.StillsStarted;

    /// <inheritdoc />
    public bool CanStayOpen => _hardware.CanStayOpen;

    /// <inheritdoc />
    public CameraHeat? OwnHeat => _hardware.OwnHeat;

    /// <inheritdoc />
    public bool HoldsAChild => _hardware.HoldsAChild;

    /// <inheritdoc />
    public CameraLoss? Lost => _hardware.Lost;

    /// <inheritdoc />
    public CaptureFailedException? FindAnotherProgram() => _hardware.FindAnotherProgram();

    /// <inheritdoc />
    public Task<CameraStill> ProveAsync(CancellationToken cancellationToken) =>
        CaptureStillAsync(PictureRequest.Usual, cancellationToken);

    /// <inheritdoc />
    public async Task<CameraStill> CaptureStillAsync(PictureRequest request, CancellationToken cancellationToken)
    {
        var still = await _hardware.CaptureStillAsync(request, cancellationToken);
        if (CallerLeaves) await caller.CancelAsync();
        return still;
    }

    /// <inheritdoc />
    public Task StopAsync() => _hardware.StopAsync();
}

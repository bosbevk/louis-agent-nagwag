using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Devices.Drivers.Camera.Hardware;
using Nagwag.Devices.Drivers.Camera.Heat;

namespace Nagwag.Devices.Drivers.Tests.Camera.Fakes;

/// <summary>
/// A camera's hardware where a test does something of its own just before a still is asked of it, or just after one
/// came, or tells of a loss of its own making, so what happens in that very moment needs no race.
/// </summary>
internal sealed class HookedCamera(ICameraHardware camera) : ICameraHardware
{
    /// <summary>What happens once the driver let a call in, before the hardware hears of it.</summary>
    public Func<Task> BeforeAStill { get; init; } = () => Task.CompletedTask;

    /// <summary>What happens once the hardware gave a still, before the driver has it.</summary>
    public Func<Task> AfterAStill { get; init; } = () => Task.CompletedTask;

    /// <summary>The loss it tells of instead of the camera's own, if any.</summary>
    public CameraLoss? LostInstead { get; set; }

    /// <inheritdoc />
    public bool CanStayOpen => camera.CanStayOpen;

    /// <inheritdoc />
    public CameraHeat? OwnHeat => camera.OwnHeat;

    /// <inheritdoc />
    public bool HoldsAChild => camera.HoldsAChild;

    /// <inheritdoc />
    public CameraLoss? Lost => LostInstead ?? camera.Lost;

    /// <inheritdoc />
    public CaptureFailedException? FindAnotherProgram() => camera.FindAnotherProgram();

    /// <inheritdoc />
    public Task<CameraStill> ProveAsync(CancellationToken cancellationToken) => camera.ProveAsync(cancellationToken);

    /// <inheritdoc />
    public async Task<CameraStill> CaptureStillAsync(PictureRequest request, CancellationToken cancellationToken)
    {
        await BeforeAStill();
        var still = await camera.CaptureStillAsync(request, cancellationToken);
        await AfterAStill();
        return still;
    }

    /// <inheritdoc />
    public Task StopAsync() => camera.StopAsync();
}

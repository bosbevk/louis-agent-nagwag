using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Devices.Drivers.Camera.Hardware;
using Nagwag.Devices.Drivers.Camera.Heat;

namespace Nagwag.Devices.Drivers.Tests.Camera.Heat.Sharing;

/// <summary>The camera's single stills, which keep how long the heat says it has rested as each is asked.</summary>
internal sealed class RestSeeingStills(ICameraHardware stills, CameraHeat heat, List<TimeSpan?> seen) : ICameraHardware
{
    /// <inheritdoc />
    public bool CanStayOpen => stills.CanStayOpen;

    /// <inheritdoc />
    public CameraHeat? OwnHeat => stills.OwnHeat;

    /// <inheritdoc />
    public bool HoldsAChild => stills.HoldsAChild;

    /// <inheritdoc />
    public CameraLoss? Lost => stills.Lost;

    /// <inheritdoc />
    public CaptureFailedException? FindAnotherProgram() => stills.FindAnotherProgram();

    /// <inheritdoc />
    public Task<CameraStill> ProveAsync(CancellationToken cancellationToken)
    {
        seen.Add(heat.RestNow());
        return stills.ProveAsync(cancellationToken);
    }

    /// <inheritdoc />
    public Task<CameraStill> CaptureStillAsync(PictureRequest request, CancellationToken cancellationToken)
    {
        seen.Add(heat.RestNow());
        return stills.CaptureStillAsync(request, cancellationToken);
    }

    /// <inheritdoc />
    public Task StopAsync() => stills.StopAsync();
}

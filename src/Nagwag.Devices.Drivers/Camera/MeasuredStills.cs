using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Devices.Drivers.Camera.Hardware;
using Nagwag.Devices.Drivers.Camera.Heat;

namespace Nagwag.Devices.Drivers.Camera;

/// <summary>
/// A camera's single stills, each of which tells the camera's heat when its program begins, how warm the camera said it
/// was, and when that program is over.
/// </summary>
/// <remarks>
/// Decorator: it stands around the stills wherever they are taken, so nobody who asks for one can forget the heat.
/// </remarks>
internal sealed class MeasuredStills(ICameraHardware stills, CameraHeat heat) : ICameraHardware
{
    /// <inheritdoc />
    public bool CanStayOpen => stills.CanStayOpen;

    /// <summary>The one it tells of each still.</summary>
    public CameraHeat OwnHeat => heat;

    /// <inheritdoc />
    public bool HoldsAChild => stills.HoldsAChild;

    /// <inheritdoc />
    public CameraLoss? Lost => stills.Lost;

    /// <inheritdoc />
    public CaptureFailedException? FindAnotherProgram() => stills.FindAnotherProgram();

    /// <inheritdoc />
    public Task<CameraStill> ProveAsync(CancellationToken cancellationToken) =>
        MeasureAsync(() => stills.ProveAsync(cancellationToken));

    /// <inheritdoc />
    public Task<CameraStill> CaptureStillAsync(PictureRequest request, CancellationToken cancellationToken) =>
        MeasureAsync(() => stills.CaptureStillAsync(request, cancellationToken));

    /// <inheritdoc />
    public Task StopAsync() => stills.StopAsync();

    /// <summary>Takes one still, and tells the heat of it from just before its program until that is over.</summary>
    private async Task<CameraStill> MeasureAsync(Func<Task<CameraStill>> takeAsync)
    {
        heat.BeginProgram();
        try
        {
            // Only a still that came says something of the heat. Nothing follows it, so one without a number is a lost
            // reading at once.
            var still = await takeAsync();
            heat.JudgeCamera(still.SensorCelsius);
            return still;
        }
        finally
        {
            heat.EndProgram();
        }
    }
}

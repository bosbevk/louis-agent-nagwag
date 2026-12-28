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
    public bool Allows(PictureRequest request) => stills.Allows(request);

    /// <inheritdoc />
    public Task<CameraStill> ProveAsync(CancellationToken cancellationToken) =>
        MeasureAsync(() => stills.ProveAsync(cancellationToken), cancellationToken);

    /// <inheritdoc />
    public Task<CameraStill> CaptureStillAsync(PictureRequest request, CancellationToken cancellationToken)
    {
        // Refused before the heat hears of a program, since none begins and the camera rests on.
        if (!Allows(request))
            return Task.FromException<CameraStill>(new ArgumentOutOfRangeException(nameof(request)));

        return MeasureAsync(() => stills.CaptureStillAsync(request, cancellationToken), cancellationToken);
    }

    /// <inheritdoc />
    public Task StopAsync() => stills.StopAsync();

    /// <summary>
    /// Takes one still, and tells the heat of it from just before its program until that is over. One whose caller has
    /// left by then is told like any other, and given to nobody.
    /// </summary>
    private async Task<CameraStill> MeasureAsync(Func<Task<CameraStill>> takeAsync,
        CancellationToken cancellationToken)
    {
        CameraStill still;
        heat.BeginProgram();
        try
        {
            // Nothing follows a single still, so one that came without a number is a lost reading at once.
            still = await takeAsync();
            heat.JudgeCamera(still.SensorCelsius);
        }
        catch (CaptureFailedException failed)
        {
            heat.JudgeFailedPhoto(failed.SensorCelsius, failed.HadTheCamera);
            throw;
        }
        finally
        {
            heat.EndProgram();
        }

        // Asked only now: the camera was that warm whoever waited, and the picture of one who left goes to nobody.
        cancellationToken.ThrowIfCancellationRequested();
        return still;
    }
}

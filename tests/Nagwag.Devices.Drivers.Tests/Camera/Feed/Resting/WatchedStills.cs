using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Devices.Drivers.Camera.Hardware;
using Nagwag.Devices.Drivers.Camera.Heat;

namespace Nagwag.Devices.Drivers.Tests.Camera.Feed.Resting;

/// <summary>
/// The single stills with somebody watching beside them, who sees whether one ever ran while the program of the camera
/// that is kept open was there.
/// </summary>
internal sealed class WatchedStills(ICameraHardware stills, WatchedFeedPort port) : ICameraHardware
{
    private volatile bool _metTheFeed;
    private int _searches;

    /// <inheritdoc />
    public bool CanStayOpen => stills.CanStayOpen;

    /// <inheritdoc />
    public CameraHeat? OwnHeat => stills.OwnHeat;

    /// <inheritdoc />
    public bool HoldsAChild => stills.HoldsAChild;

    /// <inheritdoc />
    public CameraLoss? Lost => stills.Lost;

    /// <summary>Whether a still ever ran while the camera's other program was there.</summary>
    public bool MetTheFeed => _metTheFeed;

    /// <summary>How often it was asked whether another camera program is there.</summary>
    public int Searches => Volatile.Read(ref _searches);

    /// <inheritdoc />
    public CaptureFailedException? FindAnotherProgram()
    {
        Interlocked.Increment(ref _searches);
        return stills.FindAnotherProgram();
    }

    /// <inheritdoc />
    public Task<CameraStill> ProveAsync(CancellationToken cancellationToken) =>
        CaptureStillAsync(PictureRequest.Usual, cancellationToken);

    /// <inheritdoc />
    public async Task<CameraStill> CaptureStillAsync(PictureRequest request, CancellationToken cancellationToken)
    {
        Look();
        try
        {
            var still = await stills.CaptureStillAsync(request, cancellationToken);

            // The pretend still takes no time at all and a real one does, so a program that comes now is seen as well.
            await Task.Yield();
            return still;
        }
        finally
        {
            Look();
        }
    }

    /// <inheritdoc />
    public Task StopAsync() => stills.StopAsync();

    /// <summary>Looks for the other program while a still runs.</summary>
    private void Look()
    {
        if (port.Programs > 0) _metTheFeed = true;
    }
}

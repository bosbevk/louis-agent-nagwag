using Nagwag.Devices.Drivers.IntegrationTests.Camera.Bench.Open.Watching;
using Nagwag.Devices.Service.Settings.Feed;

namespace Nagwag.Devices.Drivers.IntegrationTests.Camera.Bench.Open.Holding;

/// <summary>
/// Opens the camera, holds it open for the time that was asked and writes down what it gave. It closes the camera
/// itself, however the hold ended, so nothing of it is left when its case looks who holds the camera.
/// </summary>
internal sealed class OpenCameraHold(WatchedCamera camera, HoldRequest request, HoldRows rows, KeptPictures? kept)
{
    /// <summary>How far apart the numbers that change slowly are written down.</summary>
    private static readonly TimeSpan SampleEvery = TimeSpan.FromSeconds(30);

    /// <summary>
    /// Holds the camera open to the end of its time. One that its heat rule closed sooner settles nothing, and one that
    /// closed for any other reason fails.
    /// </summary>
    public async Task RunAsync(CancellationToken cancellationToken)
    {
        if (kept is not null) camera.Port.Keep = kept.Notice;

        var proofs = camera.Port.Newest;
        rows.WriteStanding("at the start");
        bool wasHeld = false;
        try
        {
            await camera.Hardware.OpenAsync(cancellationToken).ConfigureAwait(false);
            wasHeld = await FollowAsync(cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            await CloseAndSumUpAsync(proofs).ConfigureAwait(false);
        }

        if (wasHeld) return;
        if (camera.Hardware.OwnHeat.ClosedForHeatAt is not null)
            Assert.Inconclusive("it grew too warm, so the heat rule closed the camera before the time was over");
        var failure = camera.Hardware.Lost?.Failure;
        Assert.Fail($"the camera closed before the time was over: {failure?.Cause} {failure?.Detail}");
    }

    /// <summary>
    /// Writes the slow numbers down until the time is over, and says whether the camera was still open then.
    /// </summary>
    private async Task<bool> FollowAsync(CancellationToken cancellationToken)
    {
        var opening = camera.Port.Newest!;
        long began = camera.Clock.GetTimestamp();
        while (!opening.Over.IsCompleted)
        {
            rows.WriteMoment(opening.Tally.SoFar);
            kept?.KeepOneIfDue();

            var left = request.Length - camera.Clock.GetElapsedTime(began);
            if (left <= TimeSpan.Zero) return true;

            var wait = Task.Delay(left < SampleEvery ? left : SampleEvery, camera.Clock, cancellationToken);
            await Task.WhenAny(opening.Over, wait).ConfigureAwait(false);
            cancellationToken.ThrowIfCancellationRequested();
        }

        return false;
    }

    /// <summary>
    /// Closes the camera and writes down what it all came to, also when the closing failed. The pictures of the proof
    /// before it never count as the hold's own.
    /// </summary>
    private async Task CloseAndSumUpAsync(WatchedFeedPort.Opening? proofs)
    {
        var opening = camera.Port.Newest;
        try
        {
            await camera.Hardware.CloseAsync().ConfigureAwait(false);
        }
        finally
        {
            if (opening is not null && opening != proofs)
                rows.WritePictures(opening.Tally, new CameraFeedOptions().PicturesPerSecond);
            rows.WriteEnds(camera.Programs.Ends);
            rows.WriteStanding("at the end");
        }
    }
}

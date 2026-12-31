using Nagwag.Devices.Drivers.Camera.Hardware;
using Nagwag.Devices.Drivers.Camera.Hardware.Feed;
using Nagwag.Devices.Drivers.Camera.Heat;

namespace Nagwag.Devices.Drivers.Camera.Feed;

/// <summary>
/// The only one who opens, reads and closes the camera's program: it takes every picture as it comes, whether or not
/// anyone waits, gives up on a camera that sends none for too long, and says why the program ended once it is gone.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
internal sealed class FeedReader(ICameraFeedPort port, FeedLimits limits, TimeProvider clock)
{
    /// <summary>
    /// Opens the camera and hands over each picture, hearing back whether the camera is open with it, with the check
    /// made once a second beside that, until it fails or is told to close. It never throws, and gives the failure, or
    /// none when it was closed as told, only once the program is gone or can't be ended.
    /// </summary>
    public async Task<CaptureFailedException?> ReadUntilItEndsAsync(Func<FeedPicture, bool> hand, Action check,
        CancellationToken closing)
    {
        ICameraFeed? feed = null;
        CaptureFailedException? failure = null;

        // The opening's limit begins once the camera is free, since the look for another program has its own.
        using var overdue = new CancellationTokenSource(Timeout.InfiniteTimeSpan, clock);
        using var ending = CancellationTokenSource.CreateLinkedTokenSource(closing, overdue.Token);
        try
        {
            using var beat = new PeriodicTimer(HeatLimits.OpenCameraCheckPeriod, clock);
            var checks = CheckAtEachBeatAsync(beat, check, ending);
            try
            {
                await port.EnsureVacantAsync(ending.Token);

                // One limit from here to the picture that opens the camera, the start of the program in it.
                overdue.CancelAfter(limits.LongestOpening);
                feed = await port.OpenAsync(ending.Token);
                await ReadAsync(feed, hand, overdue, ending.Token);
            }
            finally
            {
                // The last check is over before the program is ended, since one that is ending sends nothing and says
                // nothing of its heat. A check that broke throws here, in place of the call-off it caused.
                beat.Dispose();
                await checks;
            }
        }
        catch (OperationCanceledException) when (closing.IsCancellationRequested)
        {
            // Told to close, which is no failure of the camera.
        }
        catch (OperationCanceledException calledOff) when (overdue.IsCancellationRequested)
        {
            // It may have said it was hot just before it fell silent, and then it is too hot and not only broken.
            failure = new CaptureFailedException(CameraCause.TimedOut)
            {
                SensorCelsius = (calledOff as FeedCalledOffException)?.SensorCelsius
            };
        }
        catch (CaptureFailedException failed)
        {
            failure = failed;
        }
        catch (Exception unforeseen)
        {
            failure = new CaptureFailedException(feed is null ? CameraCause.StartFailed : CameraCause.ReadFailed,
                null, unforeseen);
        }

        return await EndAsync(feed, failure);
    }

    /// <summary>
    /// Closes the feed, if one was opened, and gives the failure the run ends on: the one it met, or none, but a
    /// program nobody saw go is one that couldn't be ended, whatever it died of.
    /// </summary>
    private async Task<CaptureFailedException?> EndAsync(ICameraFeed? feed, CaptureFailedException? failure)
    {
        Exception? underneath = failure;
        try
        {
            // Nothing calls this off, so a program is never left half ended.
            if (feed is not null) await feed.DisposeAsync();
            if (!port.HoldsAChild) return failure;
        }
        catch (Exception unforeseen)
        {
            // The port promises this never happens. If it does, everyone waiting must still hear that the run is over.
            underneath = unforeseen;
        }

        // How warm the camera was stays with it, since the heat hears only this failure.
        return new CaptureFailedException(CameraCause.Unreapable, failure?.Detail, underneath)
        {
            SensorCelsius = failure?.SensorCelsius
        };
    }

    /// <summary>
    /// Makes the check at each beat, beside whatever read is under way and never one of its own. A check that breaks
    /// calls the reading off, since a camera nobody checks may not stay open.
    /// </summary>
    private static async Task CheckAtEachBeatAsync(PeriodicTimer beat, Action check, CancellationTokenSource ending)
    {
        try
        {
            while (await beat.WaitForNextTickAsync()) check();
        }
        catch
        {
            await ending.CancelAsync();
            throw;
        }
    }

    /// <summary>
    /// Reads every picture as it comes and hands each one over, until it is called off: told to close, or because no
    /// picture came in time.
    /// </summary>
    private async Task ReadAsync(ICameraFeed feed, Func<FeedPicture, bool> hand, CancellationTokenSource overdue,
        CancellationToken ending)
    {
        while (true)
        {
            // Asked each time, since a feed that always has a picture ready never gets to look at the call-off itself.
            ending.ThrowIfCancellationRequested();
            var picture = await feed.ReadAsync(ending);

            // Each picture of an open camera starts its time again. One that opened nothing leaves the opening's own.
            if (hand(picture)) overdue.CancelAfter(limits.LongestQuiet);
        }
    }
}

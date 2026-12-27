using Nagwag.Devices.Drivers.Camera.Hardware;

namespace Nagwag.Devices.Drivers.Camera;

/// <summary>
/// Waits for what the driver's stop has ended, the stills it called off and the camera it closed, no longer than that
/// stop may take.
/// </summary>
internal static class CameraEnding
{
    /// <summary>Whether what the stop waits for ended well before the deadline.</summary>
    public static async Task<bool> HasEndedAsync(Task ending, CancellationToken cancellationToken)
    {
        // It may still fail once this has left at the deadline, and somebody must see that too.
        _ = SeeTheEndOfAsync(ending);
        try
        {
            await ending.WaitAsync(cancellationToken);
            return true;
        }
        catch (CaptureFailedException)
        {
            // The port couldn't see the open camera's program gone.
            return false;
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            // The deadline came first: the child may still hold the camera, so it is never taken as gone.
            return false;
        }
    }

    /// <summary>Waits for this to end, however long it takes, so a failure after its caller left is seen.</summary>
    private static async Task SeeTheEndOfAsync(Task ending) =>
        await ending.ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
}

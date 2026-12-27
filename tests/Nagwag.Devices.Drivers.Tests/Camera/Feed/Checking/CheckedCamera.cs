namespace Nagwag.Devices.Drivers.Tests.Camera.Feed.Checking;

/// <summary>
/// Lets time pass over an open camera in small steps, so a test sees between which two pictures it closes by itself.
/// </summary>
internal static class CheckedCamera
{
    /// <summary>The longest an open camera goes without asking whether it may stay open.</summary>
    public static readonly TimeSpan Second = TimeSpan.FromSeconds(1);

    /// <summary>How far the clock moves at a time.</summary>
    private static readonly TimeSpan Step = TimeSpan.FromMilliseconds(100);

    /// <summary>How long real time is given for one step to be dealt with.</summary>
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(5);

    /// <summary>
    /// Lets time go by for this long at most, and gives how long it took until the camera's program was told to end, or
    /// none when it is open still. The clock never moves past a picture that nobody has read.
    /// </summary>
    public static async Task<TimeSpan?> TimeToItsClosingAsync(FeedBench bench, TimeSpan atMost)
    {
        long began = bench.Clock.GetTimestamp();
        while (bench.Clock.GetElapsedTime(began) < atMost)
            if (!await MoveOnAsync(bench, Step))
                return bench.Clock.GetElapsedTime(began);

        // The last picture may still be on its way.
        return await MoveOnAsync(bench, TimeSpan.Zero) ? null : bench.Clock.GetElapsedTime(began);
    }

    /// <summary>
    /// Moves the clock on once by this much, as soon as every picture sent was dealt with, and answers whether it did.
    /// It doesn't once the camera is told to close.
    /// </summary>
    private static async Task<bool> MoveOnAsync(FeedBench bench, TimeSpan time)
    {
        long since = TimeProvider.System.GetTimestamp();
        while (!bench.Port.ClosingReached.IsCompleted)
        {
            if (bench.Port.TryMoveOn(time)) return true;

            Assert.That(TimeProvider.System.GetElapsedTime(since), Is.LessThan(Patience), "the reader stopped reading");
            await Task.Yield();
        }

        return false;
    }
}

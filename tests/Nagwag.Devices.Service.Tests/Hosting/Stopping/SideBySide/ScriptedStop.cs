using Nagwag.Devices.Contract.Stopping;

namespace Nagwag.Devices.Service.Tests.Hosting.Stopping.SideBySide;

/// <summary>
/// A driver whose stop does what the test says, and which keeps on the test's clock how long after it was made its stop
/// ended.
/// </summary>
internal sealed class ScriptedStop(TimeProvider time, Func<CancellationToken, Task> work) : IStops
{
    private readonly long _madeAt = time.GetTimestamp();
    private readonly TaskCompletionSource _underWay = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly TaskCompletionSource _ended = new(TaskCreationOptions.RunContinuationsAsynchronously);

    /// <summary>Done once its stop was asked and is under way; one that blocks its thread never says so.</summary>
    public Task UnderWay => _underWay.Task;

    /// <summary>Done once its stop ended well.</summary>
    public Task Ended => _ended.Task;

    /// <summary>How long after it was made its stop ended well, or nothing when it didn't.</summary>
    public TimeSpan? EndedAfter { get; private set; }

    /// <summary>A driver whose stop takes this long on the test's clock, unless its token ends first.</summary>
    public static ScriptedStop Taking(TimeProvider time, TimeSpan takes) =>
        new(time, token => Task.Delay(takes, time, token));

    /// <summary>A driver whose stop ends at once.</summary>
    public static ScriptedStop AtOnce(TimeProvider time) => new(time, _ => Task.CompletedTask);

    /// <summary>
    /// A driver whose stop blocks the thread it was asked on until this ends, as a call stuck in the kernel would.
    /// </summary>
    public static ScriptedStop Blocking(TimeProvider time, Task until) =>
        new(time, _ =>
        {
            until.GetAwaiter().GetResult();
            return Task.CompletedTask;
        });

    /// <summary>Does the test's work, then keeps when it ended.</summary>
    public async Task StopAsync(CancellationToken cancellationToken)
    {
        // Said only once the work is under way, so a clock moved after it moves the work's own timer too.
        var working = work(cancellationToken);
        _underWay.TrySetResult();
        await working;

        EndedAfter = time.GetElapsedTime(_madeAt);
        _ended.TrySetResult();
    }
}

using System.Runtime.CompilerServices;

namespace Nagwag.Devices.Drivers.IntegrationTests.Bench.Bounds;

/// <summary>
/// Runs a bench rig's calls, each under a deadline at which its caller is let go whatever the driver does. It also
/// knows whether any of them still runs.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
public sealed class BenchBound(TimeProvider time)
{
    /// <summary>The longest time a timer can wait.</summary>
    private static readonly TimeSpan LongestDeadline = TimeSpan.FromMilliseconds(uint.MaxValue - 1L);

    private int _running;

    /// <summary>Whether a call or a stop hasn't ended yet, though its caller may be long gone.</summary>
    public bool HasCallsRunning => Volatile.Read(ref _running) > 0;

    /// <summary>
    /// Throws when this is no time to end a call at: one that has already passed, or one that no timer ever reaches.
    /// The failure names the call.
    /// </summary>
    public static void RefuseUnlessADeadline(TimeSpan deadline, string callName)
    {
        if (deadline <= TimeSpan.Zero || deadline > LongestDeadline)
            throw new ArgumentOutOfRangeException(nameof(deadline), $"{deadline} isn't a deadline for {callName}");
    }

    /// <summary>
    /// Gives back what the call answers, or throws a <see cref="TimeoutException"/> when it hadn't ended at its
    /// deadline. A caller that gives up before then still waits for the driver's own answer.
    /// </summary>
    public async Task<T> RunAsync<T>(
        Func<CancellationToken, Task<T>> call, TimeSpan deadline, CancellationToken cancellationToken,
        [CallerArgumentExpression(nameof(call))] string callName = "")
    {
        RefuseUnlessADeadline(deadline, callName);

        // The call counts before it starts, and runs on another thread, so one that blocks its thread holds no caller.
        var source = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        var token = source.Token;
        Interlocked.Increment(ref _running);
        var running = Task.Run(() => RunCountedAsync(call, token), CancellationToken.None);

        // One timer decides alone whether the call was in time, and only then is the token ended. With a second timer
        // on the token, a driver that gave up at the deadline would now and then be heard before the deadline was.
        var ending = Task.CompletedTask;
        try
        {
            return await running.WaitAsync(deadline, time, CancellationToken.None).ConfigureAwait(false);
        }
        catch (TimeoutException timeout) when (!IsTheDriversOwn(timeout, running))
        {
            // The token has ended once this returns. What the driver hung on it runs elsewhere, so it can't hold us.
            ending = source.CancelAsync();
            throw new TimeoutException($"{callName} hadn't ended at its deadline of {deadline}");
        }
        finally
        {
            _ = LetGoAsync(source, running, ending);
        }
    }

    /// <summary>Runs a call that answers nothing in the same way.</summary>
    public Task RunAsync(
        Func<CancellationToken, Task> call, TimeSpan deadline, CancellationToken cancellationToken,
        [CallerArgumentExpression(nameof(call))] string callName = "")
    {
        return RunAsync(AnswerOnceDoneAsync, deadline, cancellationToken, callName);

        async Task<bool> AnswerOnceDoneAsync(CancellationToken token)
        {
            await call(token).ConfigureAwait(false);
            return true;
        }
    }

    /// <summary>Runs a stop and waits for it in the same way. Nobody can give a stop up.</summary>
    public Task StopAsync(
        Func<CancellationToken, Task> stop, TimeSpan deadline,
        [CallerArgumentExpression(nameof(stop))] string stopName = "") =>
        RunAsync(stop, deadline, CancellationToken.None, stopName);

    /// <summary>Makes the call, and takes it off the count before anyone can know that it ended.</summary>
    private async Task<T> RunCountedAsync<T>(Func<CancellationToken, Task<T>> call, CancellationToken token)
    {
        try
        {
            return await call(token).ConfigureAwait(false);
        }
        finally
        {
            Interlocked.Decrement(ref _running);
        }
    }

    /// <summary>Whether the driver threw this timeout itself, in time.</summary>
    private static bool IsTheDriversOwn(TimeoutException timeout, Task running) =>
        ReferenceEquals(timeout, running.Exception?.InnerException);

    /// <summary>
    /// Lets the call's token source go once the driver is done with it, and looks at a failure that comes too late for
    /// the caller.
    /// </summary>
    private static async Task LetGoAsync(CancellationTokenSource source, Task running, Task ending)
    {
        // Letting the source go waits for whatever still runs on its token, so it is never done on the caller's thread.
        await running.ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing | ConfigureAwaitOptions.ForceYielding);
        await ending.ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
        source.Dispose();
    }
}

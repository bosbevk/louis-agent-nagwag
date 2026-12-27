using LouisAgent.Abstractions.Messages;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Service.Diagnostics;
using Nagwag.Devices.Service.Health.Failures;
using Nagwag.Devices.Service.Messages.TimedOut;
using Nagwag.Devices.Service.Messages.TimedOut.Holes;

namespace Nagwag.Devices.Service.Health.TimedOut;

/// <summary>
/// Runs a driver's call within a deadline on the device's clock: its caller is let go at the deadline whatever the
/// driver does, and while the call still runs past it, no other call with a deadline reaches its parts. A caller who
/// cancels is let go at once, or once the driver's call ends, as it asks.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
public sealed class OverdueCalls(TimeProvider time, ILogger<OverdueCalls> logger)
{
    private readonly Lock _gate = new();
    private readonly List<Flight> _flights = [];

    /// <summary>
    /// Runs the call for these parts, and answers what it answers within the deadline. A call that misses it, or is
    /// asked while an earlier call to any of its parts still runs past its own, fails as a driver timed out.
    /// </summary>
    public async Task<T> RunAsync<T>(
        IReadOnlyList<DevicePart> parts, Func<CancellationToken, Task<T>> call, TimeSpan deadline,
        CallerRelease release, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        // The steady time, which runs on when the time of day is set right.
        var startedAt = time.GetTimestamp();
        if (Overdue(parts))
            throw new DriverTimedOutException(parts);

        // The driver's token ends at the deadline or with the caller; the call runs on a thread of its own, so a
        // driver that blocks its thread holds no caller, and the watch on the device's clock lets the caller go. The
        // watch is the call's own, never the caller's, so the call is still kept after a caller leaves.
        var timer = new CancellationTokenSource(deadline, time);
        var linked = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, timer.Token);
        var running = Task.Run(() => call(linked.Token), CancellationToken.None);
        var watch = WatchAsync(parts, running, deadline, timer, cancellationToken);
        var flight = new Flight(parts, startedAt, deadline, running, watch);
        Fly(flight);
        _ = KeepAsync(flight, [timer, linked]);

        // The caller's cancellation reaches the driver through its token either way; a caller held to the call's end
        // waits for the driver to stop, the deadline at the latest, so what it holds for the call is never freed while
        // the driver is still in it.
        var waited = release == CallerRelease.WhenTheCallEnds ? watch : watch.WaitAsync(cancellationToken);
        return await waited;
    }

    /// <summary>
    /// Waits for the call, its deadline at most, and fails as a driver timed out when the call missed it. That is
    /// judged here alone, once for each call, so the log and a caller who still waits hear the same.
    /// </summary>
    private async Task<T> WatchAsync<T>(
        IReadOnlyList<DevicePart> parts, Task<T> running, TimeSpan deadline, CancellationTokenSource timer,
        CancellationToken caller)
    {
        try
        {
            return await running.WaitAsync(deadline, time, CancellationToken.None).ConfigureAwait(false);
        }
        catch (TimeoutException timeout) when (!IsTheDriversOwn(timeout, running))
        {
            throw new DriverTimedOutException(parts, deadline);
        }
        catch (OperationCanceledException) when (timer.IsCancellationRequested && !caller.IsCancellationRequested)
        {
            // The driver gave up when its token ended at the deadline, before this wait saw the deadline itself: it
            // timed out all the same. A caller who cancelled asked it to stop, so that is no missed deadline.
            throw new DriverTimedOutException(parts, deadline);
        }
    }

    /// <summary>
    /// Waits out the call behind its caller: logs it once at the deadline it missed and once as it ends, then lets
    /// its parts be reached again and lets its token sources go.
    /// </summary>
    private async Task KeepAsync(Flight flight, CancellationTokenSource[] sources)
    {
        try
        {
            await flight.Watch.ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
            if (flight.Watch.Exception?.InnerException is not DriverTimedOutException missed ||
                IsTheDriversOwn(missed, flight.Running))
                return;

            var named = HealthLines.Named(flight.Parts);
            var timedOut = new CallTimedOutHoles(named, flight.Deadline);
            logger.LogWarning("{TimedOut}", MessageText.Format(TimedOutMessage.CallTimedOut, timedOut));

            // A driver that gave up at the deadline has ended already, and its end is said too, since the line above
            // tells a reader that the parts are out of reach until then.
            await flight.Running.ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
            LogEnd(flight.Running, named);
        }
        finally
        {
            Land(flight);
            foreach (var source in sources)
                source.Dispose();
        }
    }

    /// <summary>Logs how an overdue call ended, too late to count.</summary>
    private void LogEnd(Task running, string named)
    {
        if (running.Exception is { } failure)
        {
            var failed = new OverdueCallFailedHoles(named, DiagnosticText.From(failure.InnerException ?? failure));
            logger.LogWarning("{Failed}", MessageText.Format(TimedOutMessage.OverdueCallFailed, failed));
            return;
        }

        var finished = new OverdueCallFinishedHoles(named);
        logger.LogInformation("{Finished}", MessageText.Format(TimedOutMessage.OverdueCallFinished, finished));
    }

    /// <summary>
    /// Whether the driver threw this timeout itself, within its deadline, so it comes back as it is and no deadline was
    /// missed.
    /// </summary>
    private static bool IsTheDriversOwn(TimeoutException timeout, Task running) =>
        ReferenceEquals(timeout, running.Exception?.InnerException);

    /// <summary>Whether a call to any of these parts still runs past its deadline now.</summary>
    private bool Overdue(IReadOnlyList<DevicePart> parts)
    {
        lock (_gate)
            return _flights.Any(flight => flight.IsOverdue(time) && flight.Parts.Intersect(parts).Any());
    }

    /// <summary>Counts a call as running.</summary>
    private void Fly(Flight flight)
    {
        lock (_gate)
            _flights.Add(flight);
    }

    /// <summary>Counts a call as ended.</summary>
    private void Land(Flight flight)
    {
        lock (_gate)
            _flights.Remove(flight);
    }

    /// <summary>
    /// A call under way: the parts it is for, the clock's timestamp as it started, its deadline, the driver's work, and
    /// the watch that lets its caller go.
    /// </summary>
    private sealed record Flight(
        IReadOnlyList<DevicePart> Parts,
        long StartedAt,
        TimeSpan Deadline,
        Task Running,
        Task Watch)
    {
        /// <summary>Whether the call still runs once its caller was let go, or its whole deadline is gone.</summary>
        public bool IsOverdue(TimeProvider time)
        {
            // The timer behind the watch can fire a little early or late by the steady time, so the first of the two to
            // say the deadline has come counts. They are asked before the driver's work: a watch that ended because the
            // work did then finds it ended, so a call that answered in time never fences.
            var deadlineCame = Watch.IsCompleted || time.GetElapsedTime(StartedAt) >= Deadline;
            return deadlineCame && !Running.IsCompleted;
        }
    }
}

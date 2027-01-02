using Nagwag.Packs.Watch.Spotting.Answers;

namespace Nagwag.Packs.Watch.Spotting;

/// <summary>
/// Asks a spotter to look, at one photo at a time and never longer than a set time. A photo that comes while it looks
/// is answered at once, so nothing queues up, and a look that can't be had is said, never read as nobody.
/// </summary>
/// <remarks>
/// Decorator: the limits hold round any spotter, whatever runs under it, and are tested once with the pretend one.
/// It never lets the inner spotter go, which is for whoever made it.
/// </remarks>
public sealed class BoundedSpotter(ISpotter inner, TimeSpan longest, TimeProvider clock) : ISpotter, IAsyncDisposable
{
    /// <summary>How many times its time a look has run when it counts as stuck.</summary>
    public const int StuckAfterTimes = 10;

    /// <summary>How many times its time a look may take that nobody waits for.</summary>
    public const int LongerTimes = 4;

    /// <summary>How long a look that gives way has to end, so the next one doesn't find it still there.</summary>
    private static readonly TimeSpan EndsWithin = TimeSpan.FromSeconds(0.5);

    /// <summary>The longest that letting go waits for the look that runs.</summary>
    private static readonly TimeSpan LongestLetGo = TimeSpan.FromSeconds(2);

    /// <summary>The most time a look may be given. With more, one that hangs would hardly ever be noticed.</summary>
    private static readonly TimeSpan MostTime = TimeSpan.FromHours(1);

    private readonly Lock _gate = new();
    private readonly TimeSpan _longest = Limiting(longest);
    private RunningLook? _latest;
    private bool _isLetGo;

    /// <inheritdoc />
    public async Task<SpotterAnswer> LookAsync(PhotoToSpot photo, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (StartUnlessOneRuns(photo, out var look) is { } refused)
            return NotSpottedFor(photo, refused);

        // How the wait ended says too little, so what happened is read from the caller's token and the look's task.
        var wait = (Task)look.Task.WaitAsync(_longest, clock, cancellationToken);
        await wait.ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);

        var wasStopped = photo.GivesWay is { } way && !await WaitLongerAsync(look, way, cancellationToken);

        // Read once: a look may end between two reads, and one that is still running must not be called failed.
        var ended = look.Task.IsCompleted;
        if (cancellationToken.IsCancellationRequested || !ended)
            look.AskToStop();

        cancellationToken.ThrowIfCancellationRequested();
        if (look.Task.IsCompletedSuccessfully)
            return await look.Task;
        if (!ended || wasStopped)
            return NotSpottedFor(photo, SpotterFailure.TooSlow);

        var cause = look.Task.Exception?.InnerException ?? new TaskCanceledException(look.Task);
        return NotSpottedFor(photo, SpotterFailure.Failed, cause);
    }

    /// <summary>
    /// Waits on for a look nobody waits for, until it ends, somebody waits for another or that longer time is up. One
    /// that didn't end by itself is stopped, which it says, and has a moment for it.
    /// </summary>
    private async Task<bool> WaitLongerAsync(RunningLook look, CancellationToken way, CancellationToken stop)
    {
        using var either = CancellationTokenSource.CreateLinkedTokenSource(way, stop);
        var wait = (Task)look.Task.WaitAsync(_longest * (LongerTimes - 1), clock, either.Token);
        await wait.ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
        if (look.Task.IsCompleted) return true;

        look.AskToStop();
        var end = (Task)look.Task.WaitAsync(EndsWithin, clock, stop);
        await end.ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
        return false;
    }

    /// <inheritdoc />
    public void Forget() => inner.Forget();

    /// <summary>Takes no new look, asks the one that runs to stop and waits a short while for it.</summary>
    public async ValueTask DisposeAsync()
    {
        if (TakeNoMore() is not { } look)
            return;

        look.AskToStop();

        // Waited for and never thrown from: how it ended is for the one who asked for it.
        var wait = (Task)look.Task.WaitAsync(LongestLetGo, clock);
        await wait.ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
    }

    /// <summary>Waits until the look that runs now has really ended, however long that takes.</summary>
    internal async Task WaitForTheLookAsync()
    {
        if (ReadLatest() is { } look)
            await ((Task)look.Task).ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
    }

    /// <summary>A time that really limits a look, or a refusal.</summary>
    private static TimeSpan Limiting(TimeSpan longest)
    {
        // Waiting without end is a negative time in .NET, so the first check refuses it too.
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(longest, TimeSpan.Zero);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(longest, MostTime);
        return longest;
    }

    /// <summary>The answer that says this photo wasn't looked at, and why.</summary>
    private static NotSpotted NotSpottedFor(PhotoToSpot photo, SpotterFailure why, Exception? cause = null) =>
        new(photo.Number, photo.TakenAt, why, cause);

    /// <summary>
    /// Starts a look at this photo, unless one still runs; then it says why not. Either way it hands out the look
    /// that runs now.
    /// </summary>
    private SpotterFailure? StartUnlessOneRuns(PhotoToSpot photo, out RunningLook look)
    {
        lock (_gate)
        {
            ObjectDisposedException.ThrowIf(_isLetGo, this);
            if (_latest is { Task.IsCompleted: false } running)
            {
                look = running;
                var isStuck = clock.GetElapsedTime(running.Started) >= _longest * StuckAfterTimes;
                return isStuck ? SpotterFailure.Stuck : SpotterFailure.Busy;
            }

            look = _latest = Start(photo);
            return null;
        }
    }

    /// <summary>Starts one look, with a stop of its own.</summary>
    private RunningLook Start(PhotoToSpot photo)
    {
        var started = clock.GetTimestamp();

        // Never disposed: it has no timer and no link, and it may be asked to stop after the look has ended.
        var stop = new CancellationTokenSource();

        // On the pool, so a look that blocks holds one of its threads and not the caller's.
        var task = Task.Run(() => inner.LookAsync(photo, stop.Token));

        // A look that fails after nobody waits for it must not go unheard.
        Observe(task);
        return new RunningLook(task, stop, started);
    }

    /// <summary>Reads a task's failure, whenever it comes, so it is never left unobserved.</summary>
    private static void Observe(Task task) =>
        _ = task.ContinueWith(
            static ended => _ = ended.Exception,
            CancellationToken.None,
            TaskContinuationOptions.OnlyOnFaulted | TaskContinuationOptions.ExecuteSynchronously,
            TaskScheduler.Default);

    /// <summary>Lets no look start from now on, and hands out the last one there was.</summary>
    private RunningLook? TakeNoMore()
    {
        lock (_gate)
        {
            _isLetGo = true;
            return _latest;
        }
    }

    /// <summary>The last look there was, running or ended.</summary>
    private RunningLook? ReadLatest()
    {
        lock (_gate)
            return _latest;
    }

    /// <summary>A look that was started: its own task, what stops it, and when it began.</summary>
    private sealed class RunningLook(Task<SpotterAnswer> task, CancellationTokenSource stop, long started)
    {
        /// <summary>Ends when the look itself has really ended.</summary>
        public Task<SpotterAnswer> Task => task;

        /// <summary>When it began, on the clock's steady time.</summary>
        public long Started => started;

        /// <summary>Tells the look to stop, without waiting for it to hear.</summary>
        public void AskToStop() => Observe(stop.CancelAsync());
    }
}

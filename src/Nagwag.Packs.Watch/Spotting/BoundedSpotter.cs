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

    /// <summary>The longest that letting go waits for the look that runs.</summary>
    private static readonly TimeSpan LongestLetGo = TimeSpan.FromSeconds(2);

    private readonly Lock _gate = new();
    private RunningLook? _latest;
    private bool _isLetGo;

    /// <inheritdoc />
    public async Task<SpotterAnswer> LookAsync(PhotoToSpot photo, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (StartUnlessOneRuns(photo, out var look) is { } refused)
            return NotSpottedFor(photo, refused);

        // How the wait ended says too little, so what happened is read from the caller's token and the look's task.
        var wait = (Task)look.Task.WaitAsync(longest, clock, cancellationToken);
        await wait.ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);

        // Read once: a look may end between two reads, and one that is still running must not be called failed.
        var ended = look.Task.IsCompleted;
        if (cancellationToken.IsCancellationRequested || !ended)
            look.AskToStop();

        cancellationToken.ThrowIfCancellationRequested();
        if (!ended)
            return NotSpottedFor(photo, SpotterFailure.TooSlow);
        if (look.Task.IsCompletedSuccessfully)
            return await look.Task;

        var cause = look.Task.Exception?.InnerException ?? new TaskCanceledException(look.Task);
        return NotSpottedFor(photo, SpotterFailure.Failed, cause);
    }

    /// <summary>Takes no new look, and waits a short while for the one that runs.</summary>
    public async ValueTask DisposeAsync()
    {
        if (TakeNoMore() is not { } look)
            return;

        // Waited for and never thrown from: how it ended is for the one who asked for it.
        var wait = (Task)look.Task.WaitAsync(LongestLetGo, clock);
        await wait.ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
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
                var isStuck = clock.GetElapsedTime(running.Started) >= longest * StuckAfterTimes;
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

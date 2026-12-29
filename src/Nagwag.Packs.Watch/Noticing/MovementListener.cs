using Nagwag.Packs.Watch.Noticing.Asking;
using Nagwag.Packs.Watch.Noticing.State;

namespace Nagwag.Packs.Watch.Noticing;

/// <summary>
/// Asks the Eye about its two sensors again and again, and tells what is worth telling, until it is let go.
/// </summary>
internal sealed class MovementListener : IAsyncDisposable
{
    private readonly Func<CancellationToken, Task<PresenceAnswer>> _ask;
    private readonly Action<Notice> _tell;
    private readonly Action<Exception> _tellEnd;
    private readonly Action<SensorsNow>? _tellNow;
    private readonly ListeningLimits _limits;
    private readonly TimeProvider _clock;
    private readonly NoticeWatch _watch;
    private readonly CancellationTokenSource _stop = new();
    private readonly Task _listening;
    private readonly TaskCompletionSource _firstWait = new(TaskCreationOptions.RunContinuationsAsynchronously);

    /// <summary>A listener whose asking is under way, on a thread of its own.</summary>
    private MovementListener(Func<CancellationToken, Task<PresenceAnswer>> ask, Action<Notice> tell,
        Action<Exception> tellEnd, ListeningLimits limits, TimeProvider clock, NoticingSensors listened,
        Action<SensorsNow>? tellNow)
    {
        _ask = ask;
        _tell = tell;
        _tellEnd = tellEnd;
        _tellNow = tellNow;
        _limits = limits;
        _clock = clock;
        _watch = new NoticeWatch(limits, clock, listened);
        // An answer that is there as it is asked for is told at once, and a log that hangs would then hold whoever
        // starts the listening.
        _listening = Task.Run(() =>
        {
            var listening = ListenAsync(_stop.Token);
            _firstWait.SetResult();
            return listening;
        }, CancellationToken.None);
    }

    /// <summary>
    /// Done once the listening has come to its first wait, or ended. A clock that a test moves has nothing to fire
    /// before that.
    /// </summary>
    public Task FirstWait => _firstWait.Task;

    /// <summary>Starts listening at once, and never on the caller's thread.</summary>
    /// <param name="ask">Asks the Eye once. It stops when its token says so.</param>
    /// <param name="tell">Gets each notice, one at a time. The next ask waits for it, so it must be quick.</param>
    /// <param name="tellEnd">Gets the fault that ended the listening, if one ever does. It is the last word.</param>
    /// <param name="limits">How often to ask, and how long to wait.</param>
    /// <param name="clock">The time, for the asks and for the notices.</param>
    /// <param name="listened">The sensors the Eye has, which alone are heard and can be told as lost.</param>
    /// <param name="tellNow">
    /// Gets what the sensors say together after each answer, after its notices. It must be quick too.
    /// </param>
    public static MovementListener Start(Func<CancellationToken, Task<PresenceAnswer>> ask, Action<Notice> tell,
        Action<Exception> tellEnd, ListeningLimits limits, TimeProvider clock,
        NoticingSensors listened = NoticingSensors.MotionSensor | NoticingSensors.Radar,
        Action<SensorsNow>? tellNow = null) =>
        new(ask, tell, tellEnd, limits, clock, listened, tellNow);

    /// <summary>Stops asking, and comes back when nothing more will be told.</summary>
    public async ValueTask DisposeAsync()
    {
        await _stop.CancelAsync();
        await _listening;
        _stop.Dispose();
    }

    /// <summary>Asks round after round, until it is stopped.</summary>
    private async Task ListenAsync(CancellationToken stop)
    {
        try
        {
            var refused = false;
            while (!stop.IsCancellationRequested)
            {
                var began = _clock.GetTimestamp();
                var answer = await AskAndTellAsync(stop);

                // The Eye refuses an ask that meets a change of its state, and a movement is short, so the first
                // refusal is asked again at once. One more is the state itself, which can last.
                if (answer.IsRefused && !refused) answer = await AskAndTellAsync(stop);
                refused = answer.IsRefused;

                var left = _limits.Every - _clock.GetElapsedTime(began);
                if (left > TimeSpan.Zero) await WaitAsync(Task.Delay(left, _clock, stop), stop);
            }
        }
        catch (OperationCanceledException) when (stop.IsCancellationRequested)
        {
            // It was let go, which is how listening ends.
        }
        catch (Exception fault)
        {
            // A fault of its own. Nobody waits for this task until the end, so without a word nobody would know.
            Guard(() => _tellEnd(fault));
        }
    }

    /// <summary>Asks once, and tells what the answer is worth.</summary>
    private async Task<PresenceAnswer> AskAndTellAsync(CancellationToken stop)
    {
        var answer = await HearAsync(stop);
        // An ask that was cut off by the end says nothing of the Eye.
        stop.ThrowIfCancellationRequested();
        Tell(_watch.Take(answer));
        return answer;
    }

    /// <summary>The answer to one ask. Whatever goes wrong with it only means that there was no reading.</summary>
    private async Task<PresenceAnswer> HearAsync(CancellationToken stop)
    {
        try
        {
            return await AskOnceAsync(stop);
        }
        catch (Exception)
        {
            return PresenceAnswer.Nothing;
        }
    }

    /// <summary>Asks once, and gives up when the answer takes too long.</summary>
    private async Task<PresenceAnswer> AskOnceAsync(CancellationToken stop)
    {
        using var over = CancellationTokenSource.CreateLinkedTokenSource(stop);
        var asked = _ask(over.Token);
        try
        {
            var inTime = asked.WaitAsync(_limits.Patience, _clock, stop);
            await WaitAsync(inTime, stop);
            return await inTime;
        }
        finally
        {
            over.Cancel();
            await SeeItEndAsync(asked, stop);
        }
    }

    /// <summary>
    /// Waits for an ask that was given up to end, so the next one doesn't run beside it. One that won't end is left
    /// behind once it had as long again as an ask may take.
    /// </summary>
    private async Task SeeItEndAsync(Task asked, CancellationToken stop)
    {
        if (asked.IsCompleted) return;
        await WaitAsync(Task.WhenAny(asked, Task.Delay(_limits.Patience, _clock, stop)), stop);
    }

    /// <summary>
    /// Waits for this to end, well or not, and tells of a silence that grows too long in the middle of it.
    /// </summary>
    private async Task WaitAsync(Task ends, CancellationToken stop)
    {
        // The timer may come a hair too early, and then the rest is waited for as well.
        while (!ends.IsCompleted && !stop.IsCancellationRequested && _watch.FindTimeLeft() is { } left)
        {
            using var over = CancellationTokenSource.CreateLinkedTokenSource(stop);
            await Task.WhenAny(ends, Task.Delay(left, _clock, over.Token));
            over.Cancel();
            if (!ends.IsCompleted) Tell(_watch.Look());
        }

        await Task.WhenAny(ends);
    }

    /// <summary>Hands on each notice, in its order, and then what the sensors say now.</summary>
    private void Tell(IReadOnlyList<Notice> notices)
    {
        foreach (var notice in notices) Guard(() => _tell(notice));
        Guard(() => _tellNow?.Invoke(_watch.SensorsNow));
    }

    /// <summary>Tells something. One that can't be told is lost alone, and everything after it goes on.</summary>
    private static void Guard(Action tell)
    {
        try
        {
            tell();
        }
        catch (Exception)
        {
            // Whoever listens is the only one to tell, and just couldn't be told.
        }
    }
}

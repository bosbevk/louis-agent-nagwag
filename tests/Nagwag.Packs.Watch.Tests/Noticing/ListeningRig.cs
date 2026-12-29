using Nagwag.Packs.Watch.Noticing;
using Nagwag.Packs.Watch.Noticing.Asking;
using Nagwag.Packs.Watch.Noticing.State;

namespace Nagwag.Packs.Watch.Tests.Noticing;

/// <summary>
/// A listener on a clock the test moves, at a pretend Eye whose answers follow a script. It keeps when each ask came
/// and what was told.
/// </summary>
internal sealed class ListeningRig : IAsyncDisposable
{
    /// <summary>What a notice says that is about the motion sensor and the radar.</summary>
    public const NoticingSensors Both = NoticingSensors.MotionSensor | NoticingSensors.Radar;

    /// <summary>How far the clock goes at a time, small enough that no round is passed over.</summary>
    private static readonly TimeSpan Step = TimeSpan.FromMilliseconds(100);

    private static readonly DateTimeOffset Began = new(2026, 12, 24, 11, 49, 10, TimeSpan.Zero);

    /// <summary>How long the start waits for the listener to come to its first wait.</summary>
    private static readonly TimeSpan Longest = TimeSpan.FromSeconds(10);

    private readonly Func<double, Reply> _script;
    private readonly MovementListener _listener;
    private readonly long _start;
    private int _open;

    /// <summary>Starts a listener at an Eye that answers by this script, given the seconds since the start.</summary>
    public ListeningRig(Func<double, Reply> script, NoticingSensors listened = Both)
    {
        _script = script;
        _start = Clock.GetTimestamp();
        _listener = MovementListener.Start(AskAsync, Hear, End, ListeningLimits.Default, Clock, listened,
            now => Nows.Add((Clock.GetElapsedTime(_start).TotalSeconds, now)));
        // The first round runs on a thread of its own, and until it waits the clock has no timer of its to fire.
        if (!_listener.FirstWait.Wait(Longest)) throw new TimeoutException("The listener never came to wait.");
    }

    /// <summary>The clock the listener goes by.</summary>
    public ListeningClock Clock { get; } = new(Began);

    /// <summary>Everything that was told, in its order.</summary>
    public List<Notice> Told { get; } = [];

    /// <summary>What the sensors said together after each answer, with the second it came.</summary>
    public List<(double At, SensorsNow Now)> Nows { get; } = [];

    /// <summary>The faults it was told that the listening ended by.</summary>
    public List<Exception> Ended { get; } = [];

    /// <summary>What happens as a notice is told, once it is kept. It is nothing at first.</summary>
    public Action<Notice> OnTold { get; set; } = _ => { };

    /// <summary>What happens as it is told of such a fault, once that is kept. It is nothing at first.</summary>
    public Action OnEnded { get; set; } = () => { };

    /// <summary>When each ask came, in seconds since the start.</summary>
    public List<double> Asked { get; } = [];

    /// <summary>The most asks that were ever open at the same time.</summary>
    public int MostOpen { get; private set; }

    /// <summary>The time of day this many seconds after the start.</summary>
    public static DateTimeOffset At(double seconds) => Began + TimeSpan.FromSeconds(seconds);

    /// <summary>
    /// Lets this many seconds pass. Past their first wait, neither the listener nor the script leaves the thread that
    /// moves the clock, so all that a step sets off is done when the step returns.
    /// </summary>
    public void Pass(double seconds)
    {
        var steps = (int)Math.Round(TimeSpan.FromSeconds(seconds) / Step);
        for (var step = 0; step < steps; step++) Clock.Advance(Step);
    }

    /// <summary>Ends the listening, as the chat's end does.</summary>
    public ValueTask DisposeAsync() => _listener.DisposeAsync();

    /// <summary>Keeps a notice, and then does what the test wants done with it.</summary>
    private void Hear(Notice notice)
    {
        Told.Add(notice);
        OnTold(notice);
    }

    /// <summary>Keeps the fault that ended the listening, and then does what the test wants done with it.</summary>
    private void End(Exception fault)
    {
        Ended.Add(fault);
        OnEnded();
    }

    /// <summary>Answers one ask by the script, and stops when the ask is given up.</summary>
    private async Task<PresenceAnswer> AskAsync(CancellationToken givenUp)
    {
        var now = Math.Round(Clock.GetElapsedTime(_start).TotalSeconds, 1);
        Asked.Add(now);
        MostOpen = Math.Max(MostOpen, ++_open);
        try
        {
            var reply = _script(now);
            if (reply.After > TimeSpan.Zero) await HoldAsync(reply, givenUp);
            return reply.Answer;
        }
        finally
        {
            _open--;
        }
    }

    /// <summary>Holds an ask for as long as the reply takes, or until it is given up and let go.</summary>
    private async Task HoldAsync(Reply reply, CancellationToken givenUp)
    {
        // A delay that is called off ends on another thread, so what ends this one is a task of its own.
        var gaveUp = new TaskCompletionSource();
        await using var _ = givenUp.Register(gaveUp.SetResult);
        await Task.WhenAny(gaveUp.Task, Task.Delay(reply.After, Clock, CancellationToken.None));
        if (!givenUp.IsCancellationRequested) return;

        if (reply.LetsGoAfter > TimeSpan.Zero)
            await Task.Delay(reply.LetsGoAfter, Clock, CancellationToken.None);
        throw new OperationCanceledException(givenUp);
    }
}

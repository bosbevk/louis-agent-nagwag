using Microsoft.Extensions.Logging;
using Nagwag.Packs.Watch.Noticing.Asking;

namespace Nagwag.Packs.Watch.Noticing.Logging;

/// <summary>
/// Listens to an Eye's two sensors for as long as a program likes, and writes what they notice in its log and nowhere
/// else. Whatever goes wrong with an ask or with the log, the listening goes on.
/// </summary>
public sealed class LoggedListening : IAsyncDisposable
{
    /// <summary>
    /// The longest the end waits for what still runs, such as a log on a disk that hangs. Whoever listened is leaving,
    /// and must be able to.
    /// </summary>
    private static readonly TimeSpan LongestEnd = TimeSpan.FromSeconds(1);

    private readonly MovementListener _listener;
    private readonly Func<ValueTask> _close;

    /// <summary>A listening that asks already.</summary>
    private LoggedListening(MovementListener listener, Func<ValueTask> close)
    {
        _listener = listener;
        _close = close;
    }

    /// <summary>
    /// Starts listening to the Eye at this address. With no address nobody can be asked, which the log then says.
    /// </summary>
    public static LoggedListening Start(Uri? eye, ILogger log)
    {
        var limits = ListeningLimits.Default;
        var sensors = new EyeSensorReader(eye, limits.Patience);
        return Start(sensors.ReadAsync, sensors.DisposeAsync, log, limits);
    }

    /// <summary>Starts listening to whatever this asks, by these limits.</summary>
    /// <param name="ask">Asks once.</param>
    /// <param name="close">Closes what was asked over, once the listening has ended.</param>
    /// <param name="log">Where the lines go.</param>
    /// <param name="limits">How often to ask, and how long to wait.</param>
    internal static LoggedListening Start(Func<CancellationToken, Task<PresenceAnswer>> ask, Func<ValueTask> close,
        ILogger log, ListeningLimits limits)
    {
        var notices = new NoticeLog(log);
        // Each ask begins on a thread of its own, so one that blocks its thread is given up like any other, and
        // whoever starts the listening never waits for one.
        var listener = MovementListener.Start(
            givenUp => Task.Run(() => ask(givenUp), CancellationToken.None),
            notices.Write, notices.WriteEnd, limits, TimeProvider.System);
        return new LoggedListening(listener, close);
    }

    /// <summary>Ends the listening. It comes back within about a second, even when an ask or the log hangs.</summary>
    public async ValueTask DisposeAsync() =>
        await Task.WhenAny(Task.Run(EndAsync), Task.Delay(LongestEnd));

    /// <summary>Stops the asking, then closes what was asked over.</summary>
    private async Task EndAsync()
    {
        await _listener.DisposeAsync();
        await _close();
    }
}

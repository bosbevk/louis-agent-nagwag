using Microsoft.Extensions.Logging;
using Nagwag.Packs.Watch.Noticing.Asking;
using Nagwag.Packs.Watch.Noticing.State;

namespace Nagwag.Packs.Watch.Noticing.Logging;

/// <summary>
/// Listens to an Eye's two sensors for as long as a program likes, and writes what they notice in its log. Whatever
/// goes wrong with an ask, with the log or with whoever hears the notices besides, the listening goes on.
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
    public static LoggedListening Start(Uri? eye, ILogger log) =>
        Start(eye, log, _ => { }, NoticingSensors.MotionSensor | NoticingSensors.Radar);

    /// <summary>Starts listening to the Eye at this address, with somebody who hears each notice too.</summary>
    /// <param name="eye">Where the Eye answers; with none nobody can be asked, which the log then says.</param>
    /// <param name="log">Where the lines go.</param>
    /// <param name="hear">Gets each notice, one at a time. The next ask waits for it, so it must be quick.</param>
    /// <param name="listened">The sensors the Eye has, which alone are listened to.</param>
    /// <param name="hearEnd">Is told when a fault of its own ends the listening, before the log is.</param>
    /// <param name="hearNow">Gets what the sensors say together after each answer.</param>
    internal static LoggedListening Start(Uri? eye, ILogger log, Action<Notice> hear, NoticingSensors listened,
        Action? hearEnd = null, Action<SensorsNow>? hearNow = null)
    {
        var limits = ListeningLimits.Default;
        var sensors = new EyeSensorReader(eye, limits.Patience);
        return Start(sensors.ReadAsync, sensors.DisposeAsync, log, limits, hear, listened, hearEnd, hearNow);
    }

    /// <summary>Starts listening to whatever this asks, by these limits.</summary>
    /// <param name="ask">Asks once.</param>
    /// <param name="close">Closes what was asked over, once the listening has ended.</param>
    /// <param name="log">Where the lines go.</param>
    /// <param name="limits">How often to ask, and how long to wait.</param>
    internal static LoggedListening Start(Func<CancellationToken, Task<PresenceAnswer>> ask, Func<ValueTask> close,
        ILogger log, ListeningLimits limits) => Start(ask, close, log, limits, _ => { });

    /// <summary>Starts listening to whatever this asks, with somebody who hears each notice too.</summary>
    /// <param name="ask">Asks once.</param>
    /// <param name="close">Closes what was asked over, once the listening has ended.</param>
    /// <param name="log">Where the lines go.</param>
    /// <param name="limits">How often to ask, and how long to wait.</param>
    /// <param name="hear">Gets each notice, one at a time. The next ask waits for it, so it must be quick.</param>
    /// <param name="listened">The sensors the Eye has, which alone are listened to.</param>
    /// <param name="hearEnd">Is told when a fault of its own ends the listening, before the log is.</param>
    /// <param name="hearNow">Gets what the sensors say together after each answer.</param>
    internal static LoggedListening Start(Func<CancellationToken, Task<PresenceAnswer>> ask, Func<ValueTask> close,
        ILogger log, ListeningLimits limits, Action<Notice> hear,
        NoticingSensors listened = NoticingSensors.MotionSensor | NoticingSensors.Radar, Action? hearEnd = null,
        Action<SensorsNow>? hearNow = null)
    {
        var notices = new NoticeLog(log);
        // Each ask begins on a thread of its own, so one that blocks its thread is given up like any other, and
        // whoever starts the listening never waits for one.
        var listener = MovementListener.Start(
            givenUp => Task.Run(() => ask(givenUp), CancellationToken.None),
            HearAndWrite, HearAndWriteEnd, limits, TimeProvider.System, listened, hearNow);
        return new LoggedListening(listener, close);

        void HearAndWriteEnd(Exception fault)
        {
            // The person first here too, since a log on a disk that hangs would keep it from them.
            try
            {
                hearEnd?.Invoke();
            }
            finally
            {
                notices.WriteEnd(fault);
            }
        }

        void HearAndWrite(Notice notice)
        {
            // Whoever hears it comes first, so a log on a full disk keeps nothing from them. The listener takes a
            // fault of either.
            try
            {
                hear(notice);
            }
            finally
            {
                notices.Write(notice);
            }
        }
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

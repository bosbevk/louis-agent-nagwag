using LouisAgent.Core.Logging;
using Nagwag.Bench.Cli.Starting;
using Nagwag.Bench.Cli.Telling;
using Nagwag.Bench.Cli.Typing;
using Nagwag.Packs.Watch;
using Nagwag.Packs.Watch.Health;
using Nagwag.Packs.Watch.Movements;
using Nagwag.Packs.Watch.Noticing;
using Nagwag.Packs.Watch.Noticing.Logging;

namespace Nagwag.Bench.Cli.Listening;

/// <summary>
/// Listens to the Eye's sensors while a chat is open, says in it what they notice and writes that in its log, and
/// answers the words a person types to the program. A single question is over too soon for any of it.
/// </summary>
/// <param name="pack">The chat's own tools for its Eye, which take one photo at a time.</param>
/// <param name="opening">The read of the Eye's health the chat opened with.</param>
/// <param name="opensPhotos">
/// Whether a photo may open by itself for a movement both sensors noticed, which the person's switch says.
/// </param>
/// <param name="limits">The chat's limits, as the person's settings said when the program started.</param>
/// <param name="sensors">The sensors the Eye has. With none there is nothing to listen to.</param>
/// <param name="show">Where a line of the program's own goes in the open chat.</param>
/// <param name="args">What the program was started with.</param>
internal sealed class ChatListening(WatchPack pack, HealthRead opening, bool opensPhotos, ChatLimits limits,
    NoticingSensors sensors, ShowLine show, IReadOnlyList<string> args) : ITypedAnswers, IAsyncDisposable
{
    private EventListening? _listening;
    private ToldLines? _told;

    /// <summary>
    /// Starts it. It is called once the chat is open, since only then its log file is, and its tools accepted.
    /// </summary>
    public void Start()
    {
        if (SingleQuestion.IsIn(args) || _told is not null) return;

        // The words a person types are answered on an Eye with no sensor too.
        _told = new ToldLines(limits.Lines, show, sensors, TimeProvider.System, AgentLogging.For<ToldLines>());
        if (sensors is NoticingSensors.None) return;

        // The lines are there before the first ask, so nothing the Eye notices comes too early for them.
        _listening = pack.StartListening(opening, opensPhotos, limits.EventPhotos,
            AgentLogging.For<LoggedListening>(), _told.Tell, sensors);
    }

    /// <inheritdoc />
    public void Quiet()
    {
        // The photos first, so none opens under the answer.
        _listening?.SetQuiet(true);
        _told?.Quiet();
    }

    /// <inheritdoc />
    public void Listen()
    {
        _listening?.SetQuiet(false);
        _told?.Listen();
    }

    /// <inheritdoc />
    public void SayEyeIsAway() => _told?.SayEyeIsAway();

    /// <inheritdoc />
    public void SayAnotherEye() => _told?.SayAnotherEye();

    /// <summary>Ends all of it side by side, within about a second, with a photo still on its way.</summary>
    public async ValueTask DisposeAsync()
    {
        var listening = _listening?.DisposeAsync().AsTask() ?? Task.CompletedTask;
        var told = _told?.DisposeAsync().AsTask() ?? Task.CompletedTask;
        await Task.WhenAll(listening, told);
    }
}

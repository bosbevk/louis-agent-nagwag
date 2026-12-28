using LouisAgent.Core.Logging;
using Nagwag.Bench.Cli.Starting;
using Nagwag.Packs.Watch;
using Nagwag.Packs.Watch.Health;
using Nagwag.Packs.Watch.Movements;
using Nagwag.Packs.Watch.Noticing;
using Nagwag.Packs.Watch.Noticing.Logging;

namespace Nagwag.Bench.Cli.Listening;

/// <summary>
/// Listens to the Eye's sensors while a chat is open, and writes what they notice in the chat's log. With the person's
/// switch on, a movement both noticed also opens a photo; a single question is over too soon for either.
/// </summary>
/// <param name="pack">The chat's own tools for its Eye, which take one photo at a time.</param>
/// <param name="opening">The read of the Eye's health the chat opened with.</param>
/// <param name="opensPhotos">Whether a photo may open by itself, which the person's switch says.</param>
/// <param name="photos">How often one may, and how long it may take.</param>
/// <param name="sensors">The sensors the Eye has. With none there is nothing to listen to.</param>
/// <param name="args">What the program was started with.</param>
internal sealed class ChatListening(WatchPack pack, HealthRead opening, bool opensPhotos, EventPhotoLimits photos,
    NoticingSensors sensors, IReadOnlyList<string> args) : IAsyncDisposable
{
    private EventListening? _listening;

    /// <summary>
    /// Starts listening. It is called once the chat is open, since only then its log file is, and its tools accepted.
    /// </summary>
    public void Start()
    {
        if (SingleQuestion.IsIn(args) || sensors is NoticingSensors.None) return;

        _listening ??=
            pack.StartListening(opening, opensPhotos, photos, AgentLogging.For<LoggedListening>(), sensors);
    }

    /// <summary>Ends the listening, within about a second, and with it a photo that is still on its way.</summary>
    public async ValueTask DisposeAsync()
    {
        if (_listening is { } listening) await listening.DisposeAsync();
    }
}

using LouisAgent.Core.Logging;
using Nagwag.Bench.Cli.Starting;
using Nagwag.Packs.Watch.Noticing.Logging;

namespace Nagwag.Bench.Cli.Listening;

/// <summary>
/// Listens to the Eye's two sensors while a chat is open, and writes what they notice in the chat's log. A single
/// question is over in a moment, so it listens to nothing.
/// </summary>
/// <param name="eye">Where the Eye answers; none when no address is safe to ask.</param>
/// <param name="args">What the program was started with.</param>
internal sealed class ChatListening(Uri? eye, IReadOnlyList<string> args) : IAsyncDisposable
{
    private LoggedListening? _listening;

    /// <summary>
    /// Starts listening. It is called once the chat is open, since only then its log file is, and its tools accepted.
    /// </summary>
    public void Start()
    {
        if (SingleQuestion.IsIn(args)) return;

        _listening ??= LoggedListening.Start(eye, AgentLogging.For<LoggedListening>());
    }

    /// <summary>Ends the listening, within a second.</summary>
    public async ValueTask DisposeAsync()
    {
        if (_listening is { } listening) await listening.DisposeAsync();
    }
}

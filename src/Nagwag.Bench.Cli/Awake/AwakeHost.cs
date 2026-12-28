using Nagwag.Bench.Cli.Typing;
using Nagwag.Packs.Watch.Movements.Waking;
using Nagwag.Packs.Watch.Movements.Waking.Words;

namespace Nagwag.Bench.Cli.Awake;

/// <summary>The open chat as the waking sees it: whom to wake, when there is room, and where to say it.</summary>
/// <remarks>Adapter (Gang of Four): the pack knows no terminal, so another program can put its own here.</remarks>
/// <param name="agent">The AI that is woken.</param>
/// <param name="pause">Whether the chat waits for a line.</param>
/// <param name="say">Where a line goes, and whether it offers a photo. It never waits.</param>
/// <param name="clock">The time, and the person's own time of day.</param>
internal sealed class AwakeHost(AwakeAgent agent, ChatPause pause, Action<string, bool> say, TimeProvider clock)
    : IAwakeHost
{
    private readonly AwakePrompt _prompt = new(clock);
    private readonly AwakeWords _words = new(clock);

    /// <inheritdoc />
    public Task WakeAsync(WakeCall call, CancellationToken cancellationToken) =>
        agent.TakeTurnAsync(_prompt.Write(call), cancellationToken);

    /// <inheritdoc />
    public Task<bool> WaitForPersonAsync(TimeSpan longest, CancellationToken cancellationToken) =>
        pause.WaitAsync(longest, clock, cancellationToken);

    /// <inheritdoc />
    public void Tell(AwakeNews news) => say(_words.Write(news), news.HasPhoto);
}

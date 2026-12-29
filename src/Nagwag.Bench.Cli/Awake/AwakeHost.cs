using LouisAgent.Abstractions.Messages;
using Nagwag.Bench.Cli.Awake.Signs;
using Nagwag.Bench.Cli.Messages.Eye;
using Nagwag.Bench.Cli.Typing;
using Nagwag.Packs.Watch.Movements.Waking;
using Nagwag.Packs.Watch.Movements.Waking.Offering;
using Nagwag.Packs.Watch.Movements.Waking.Signs;
using Nagwag.Packs.Watch.Movements.Waking.Told;
using Nagwag.Packs.Watch.Movements.Waking.Words;

namespace Nagwag.Bench.Cli.Awake;

/// <summary>The open chat as the waking sees it: whom to wake, when there is room, and where to say it.</summary>
/// <remarks>Adapter (Gang of Four): the pack knows no terminal, so another program can put its own here.</remarks>
/// <param name="agent">The AI that is woken.</param>
/// <param name="pause">Whether the chat waits for a line.</param>
/// <param name="say">Where a line goes, whether it offers a photo and what it is about. It never waits.</param>
/// <param name="sayBeside">Where a line goes that leaves an offer as it is. It never waits either.</param>
/// <param name="pass">
/// Where a short line goes that only says the watching goes on. It offers nothing and replaces one not yet seen.
/// </param>
/// <param name="clock">The time, and the person's own time of day.</param>
/// <param name="notes">Where what they are told is kept, for the AI they talk to.</param>
internal sealed class AwakeHost(AwakeAgent agent, ChatPause pause, Action<string, bool, AwakeNews> say,
    Action<string> sayBeside, Action<string> pass, TimeProvider clock, WatchNotes notes) : IAwakeHost
{
    private readonly AwakePrompt _prompt = new(clock);
    private readonly AwakeWords _words = new(clock);
    private readonly SignWords _signs = new(clock);

    /// <inheritdoc />
    public void TellSign(SignOfLife sign) => pass(_signs.Write(sign));

    /// <inheritdoc />
    public Task WakeAsync(WakeCall call, CancellationToken cancellationToken) =>
        agent.TakeTurnAsync(_prompt.Write(call), cancellationToken);

    /// <inheritdoc />
    public decimal? LastTurnCost() => agent.LastTurnCost;

    /// <inheritdoc />
    public Task<bool> WaitForPersonAsync(TimeSpan longest, CancellationToken cancellationToken) =>
        pause.WaitAsync(longest, clock, cancellationToken);

    /// <inheritdoc />
    public void Tell(AwakeNews news, NewsOrigin origin)
    {
        var (sentence, inFull, line) = _words.Read(news);
        // Kept before it is said, so whoever answers the line finds it here.
        notes.Add(origin, news.At, sentence, inFull);
        say(line, news.HasPhoto, news);
    }

    /// <inheritdoc />
    public void TellMarked(ShownPhoto shown)
    {
        TypedUserText[] texts = shown switch
        {
            ShownPhoto.WithNobodyMarked => [TypedUserText.PhotoMarked, TypedUserText.NobodyMarked],
            ShownPhoto.WithSomethingUnmarked => [TypedUserText.PhotoMarked, TypedUserText.SomethingUnmarked],
            _ => [TypedUserText.PhotoMarked]
        };
        sayBeside(string.Join(' ', texts.Select(text => MessageText.Format(text))));
    }
}

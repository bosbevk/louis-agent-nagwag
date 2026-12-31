using Nagwag.Bench.Cli.Awake.Signs;
using Nagwag.Bench.Cli.Photos.Viewing;
using Nagwag.Bench.Cli.Telling.Blocks;
using Nagwag.Bench.Cli.Typing;
using Nagwag.Packs.Watch.Movements.Recording;
using Nagwag.Packs.Watch.Movements.Waking;
using Nagwag.Packs.Watch.Movements.Waking.Signs;
using Nagwag.Packs.Watch.Movements.Waking.Told;
using Nagwag.Packs.Watch.Movements.Waking.Words;
using Nagwag.Packs.Watch.Movements.Waking.Words.Helpers;
using Nagwag.Packs.Watch.Photos.Showing.Marked;

namespace Nagwag.Bench.Cli.Awake;

/// <summary>The open chat as the waking sees it: whom to wake, when there is room, and where to say it.</summary>
/// <remarks>Adapter (Gang of Four): the pack knows no terminal, so another program can put its own here.</remarks>
/// <param name="agent">The AI that is woken.</param>
/// <param name="pause">Whether the chat waits for a line.</param>
/// <param name="say">Where a line goes, what photo it offers and what it is about. It never waits.</param>
/// <param name="sayBeside">Where a line goes that offers nothing and is no news. It never waits either.</param>
/// <param name="pass">
/// Where a short line goes that only says the watching goes on. It offers nothing and replaces one not yet seen.
/// </param>
/// <param name="clock">The time, and the person's own time of day.</param>
/// <param name="notes">Where what they are told is kept, for the AI they talk to.</param>
internal sealed class AwakeHost(AwakeAgent agent, ChatPause pause, SayLine say, Action<string> sayBeside,
    Action<string> pass, TimeProvider clock, WatchNotes notes) : IAwakeHost
{
    private readonly AwakePrompt _prompt = new(clock);
    private readonly AwakeWords _words = new(clock);
    private readonly SignWords _signs = new(clock);
    private readonly PhotoBlocks _blocks = new(say, clock);

    /// <summary>Where the host can record the test a person started.</summary>
    public Action<WatchPhotoRead>? RecordTestRead { get; init; }

    /// <inheritdoc />
    public void TellSign(SignOfLife sign) => pass(_signs.Write(sign));

    /// <inheritdoc />
    public void BeginTurn() => agent.BeginTurn();

    /// <inheritdoc />
    public Task WakeAsync(WakeCall call, CancellationToken cancellationToken) =>
        agent.TakeTurnAsync(_prompt.Write(call), cancellationToken);

    /// <inheritdoc />
    public Task<bool> WaitForPersonAsync(TimeSpan longest, CancellationToken cancellationToken) =>
        pause.WaitAsync(longest, clock, cancellationToken);

    /// <inheritdoc />
    public void Tell(AwakeNews news, NewsOrigin origin)
    {
        var (sentence, inFull, line) = _words.Read(news);
        // Kept before it is said, so whoever answers the line finds it here.
        notes.Add(origin, news.At, sentence, inFull);
        var offer = news.HasPhoto && origin.Photo is { } photo ? new ShownOffer(photo, news.At) : null;
        if (!_blocks.TryAnswer(news, sentence, offer)) say(line, offer, news);
    }

    /// <inheritdoc />
    public void TellFinding(HelperFinding finding) => _blocks.Take(finding);

    /// <summary>The person wants quiet, so no photo's line that still waits is shown.</summary>
    public void Hush() => _blocks.Hush();

    /// <inheritdoc />
    public void RecordTestLine(AwakeNews news, Func<OfferedPhoto> findPhoto)
    {
        if (RecordTestRead is not { } record) return;

        var (_, inFull, line) = _words.Read(news);
        var photo = findPhoto();
        var explanation = inFull is null ? line : string.Join('\n', line, inFull);
        record(new WatchPhotoRead(photo.Photo, WatchPhotoStage.Told, photo.Marks, explanation));
    }

    /// <inheritdoc />
    public void TellMarked(OpenedPhoto opened)
    {
        if (OpenedWords.TellFollowed(opened) is { } line) sayBeside(line);
    }
}

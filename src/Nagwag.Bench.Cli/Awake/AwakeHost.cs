using Nagwag.Bench.Cli.Awake.Placing;
using Nagwag.Bench.Cli.Awake.Signs;
using Nagwag.Bench.Cli.Photos.Viewing;
using Nagwag.Bench.Cli.Telling.Blocks;
using Nagwag.Bench.Cli.Telling.Drawing;
using Nagwag.Bench.Cli.Telling.Names;
using Nagwag.Bench.Cli.Typing;
using Nagwag.Packs.Watch.Movements.Recording;
using Nagwag.Packs.Watch.Movements.Waking;
using Nagwag.Packs.Watch.Movements.Waking.Signs;
using Nagwag.Packs.Watch.Movements.Waking.Told;
using Nagwag.Packs.Watch.Movements.Waking.Words;
using Nagwag.Packs.Watch.Movements.Waking.Words.Helpers;
using Nagwag.Packs.Watch.Photos;
using Nagwag.Packs.Watch.Photos.Losing;
using Nagwag.Packs.Watch.Photos.Showing.Marked;
using Nagwag.Packs.Watch.Photos.Streaming;
using Nagwag.Packs.Watch.Reading.Form;

namespace Nagwag.Bench.Cli.Awake;

/// <summary>The open chat as the waking sees it: whom to wake, and where to say it.</summary>
/// <remarks>Adapter (Gang of Four): the pack knows no terminal, so another program can put its own here.</remarks>
/// <param name="agent">The AI that is woken.</param>
/// <param name="say">Where a line goes, what photo it offers and what it is about. It never waits.</param>
/// <param name="sayBeside">Where a line goes that offers nothing and is no news. It never waits either.</param>
/// <param name="pass">
/// Where a short line goes that only says the watching goes on. It offers nothing and replaces one not yet seen.
/// </param>
/// <param name="clock">The time, and the person's own time of day.</param>
/// <param name="notes">Where what they are told is kept, for the AI they talk to.</param>
internal sealed class AwakeHost(AwakeAgent agent, SayLine say, Action<string> sayBeside, Action<ChatText> pass,
    TimeProvider clock, WatchNotes notes) : IAwakeHost
{
    private readonly AwakePrompt _prompt = new(clock);
    private readonly AwakeWords _words = new(clock);
    private readonly SignWords _signs = new(clock);
    private readonly LossWords _losses = new(clock);
    private readonly PhotoBlocks _blocks = new(say, clock);

    /// <summary>Whether somebody was seen since it was last said that it is quiet.</summary>
    private volatile bool _wasSomebodyThere;

    /// <summary>Where the host can record the test a person started.</summary>
    public Action<WatchPhotoRead>? RecordTestRead { get; init; }

    /// <inheritdoc />
    public void TellSign(SignOfLife sign)
    {
        if (_signs.Write(sign, _wasSomebodyThere) is not { } sentence) return;

        var line = sentence with { Words = SomebodyWords.Tell(WornNames.Tell(sentence.Words, [])) };
        if (sign.Kind is SignKind.SensorsQuiet) _wasSomebodyThere = false;
        // Whoever is still there, and that nobody came back, is told once, so nothing may take its place.
        if (sign.Kind is SignKind.StillThere or SignKind.QuietAgain) say(line, offer: null);
        else pass(line);
    }

    /// <inheritdoc />
    public void TellSingles(StreamTrouble why) => say(_signs.Write(why), offer: null);

    /// <inheritdoc />
    public void TellLost(PhotoLoss loss) => say(_losses.Write(loss), offer: null);

    /// <inheritdoc />
    public void BeginTurn() => agent.BeginTurn();

    /// <inheritdoc />
    public Task WakeAsync(WakeCall call, CancellationToken cancellationToken) =>
        agent.TakeTurnAsync(_prompt.Write(call), cancellationToken);

    /// <inheritdoc />
    public void Tell(AwakeNews news, NewsOrigin origin)
    {
        var (sentence, inFull, line) = _words.Read(news);
        // Kept before it is said, so whoever answers the line finds it here.
        notes.Add(origin, news.At, sentence, inFull);
        var offer = news.HasPhoto && origin.Photo is { } photo ? new ShownOffer(photo, news.At) : null;
        var isSomebody = news is { Sees: PeopleSeen.One or PeopleSeen.MoreThanOne } or { First.Sure: true };
        if (isSomebody) _wasSomebodyThere = true;
        if (_blocks.TryAnswer(news, sentence, offer)) return;

        var text = new ChatText(line)
        {
            Voice = BlockWords.VoiceOf(news),
            At = news.Why is null ? news.At : clock.GetUtcNow(),
            Leaves = isSomebody ? WhoIsThere.Somebody : WhoIsThere.Unsaid
        };
        say(text, offer, news);
    }

    /// <inheritdoc />
    public void KeepAside(AwakeNews news, EyePhoto photo) =>
        notes.KeepAside(news.At, photo, _words.Read(news).Sentence);

    /// <inheritdoc />
    public void TellFinding(HelperFinding finding)
    {
        // The model decides who is there, and a finder alone may take a bush for somebody.
        if (finding is { Who: HelperName.LookingAgent, Sees: HelperSight.Somebody }) _wasSomebodyThere = true;
        _blocks.Take(finding);
    }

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

using System.Collections.Concurrent;
using Microsoft.Extensions.Logging.Abstractions;
using Nagwag.Bench.Cli.Awake;
using Nagwag.Bench.Cli.Starting;
using Nagwag.Bench.Cli.Telling;
using Nagwag.Bench.Cli.Typing;
using Nagwag.Packs.Watch.Movements.Waking;
using Nagwag.Packs.Watch.Movements.Waking.Signs;
using Nagwag.Packs.Watch.Movements.Waking.Told;
using Nagwag.Packs.Watch.Movements.Waking.Turns;
using Nagwag.Packs.Watch.Movements.Waking.Words;
using Nagwag.Packs.Watch.Movements.Waking.Words.Helpers;
using Nagwag.Packs.Watch.Noticing;
using Nagwag.Packs.Watch.Photos.Showing.Marked;

namespace Nagwag.Bench.Checks.Visits.Plays;

/// <summary>
/// The chat a visit is told in, with its own blocks and lines, on no screen. The Manager is a script that has nothing
/// to add, and what it would have read is kept.
/// </summary>
internal sealed class VisitHost : IAwakeHost, IAsyncDisposable
{
    private readonly ConcurrentQueue<VisitLine> _lines = new();
    private readonly AwakeTurn _turn;
    private readonly AwakeHost _chat;

    /// <summary>One whose Manager ends this turn.</summary>
    public VisitHost(ChatLimits limits, AwakeTurn turn)
    {
        _turn = turn;
        Told = new ToldLines(limits.Lines, text =>
        {
            Keep(VisitReader.Person, text.Words);
            return null;
        }, NoticingSensors.MotionSensor | NoticingSensors.Radar, TimeProvider.System, NullLogger.Instance)
        {
            AwaitsPhotos = true
        };
        _chat = new AwakeHost(null!, new ChatPause(), Told.Say, Told.SayBeside, Told.SayPassing, TimeProvider.System,
            new WatchNotes(TimeProvider.System));
    }

    /// <summary>The chat's own lines.</summary>
    public ToldLines Told { get; }

    /// <summary>All that was read, by the person and by the Manager.</summary>
    public IReadOnlyList<VisitLine> Lines => [.. _lines];

    /// <inheritdoc />
    public void BeginTurn() { }

    /// <inheritdoc />
    public Task WakeAsync(WakeCall call, CancellationToken cancellationToken)
    {
        Keep(VisitReader.Manager, call.Looked ?? "");
        _turn.TryConclude(Finding.NothingNew, "", cancellationToken);
        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public Task<bool> WaitForPersonAsync(TimeSpan longest, CancellationToken cancellationToken) =>
        Task.FromResult(true);

    /// <inheritdoc />
    public void Tell(AwakeNews news, NewsOrigin origin) => _chat.Tell(news, origin);

    /// <inheritdoc />
    public void TellFinding(HelperFinding finding)
    {
        Keep(VisitReader.Nobody, finding.Who is HelperName.LookingAgent ? VisitLine.Answered : "");
        _chat.TellFinding(finding);
    }

    /// <inheritdoc />
    public void TellMarked(OpenedPhoto opened) => _chat.TellMarked(opened);

    /// <inheritdoc />
    public void TellSign(SignOfLife sign) => _chat.TellSign(sign);

    /// <summary>Lets its lines go, once they are all said.</summary>
    public ValueTask DisposeAsync() => Told.DisposeAsync();

    private void Keep(VisitReader reader, string text) =>
        _lines.Enqueue(new VisitLine(DateTimeOffset.UtcNow, reader, text));
}

using System.Collections.Concurrent;
using Microsoft.Extensions.AI;
using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Packs.Watch.Health;
using Nagwag.Packs.Watch.Movements.Recording;
using Nagwag.Packs.Watch.Movements.Waking;
using Nagwag.Packs.Watch.Movements.Waking.Following.Judging;
using Nagwag.Packs.Watch.Spotting;
using Nagwag.Packs.Watch.Spotting.Boxes;
using Nagwag.Packs.Watch.Spotting.Pretend;
using Nagwag.Packs.Watch.Spotting.Stills;
using Nagwag.Packs.Watch.Spotting.Tracks;

namespace Nagwag.Packs.Watch.Tests.Movements.Waking.Following.Judging;

/// <summary>A visit the program follows by itself with a pretend person finder in front of the reader.</summary>
internal sealed class JudgeRig : IAsyncDisposable
{
    /// <summary>Somebody the finder is sure of, at the left.</summary>
    public static readonly SpottedBox Person = new(SpottedKind.Person, new ViewArea(0.1, 0.3, 0.2, 0.6), 0.87);

    private readonly ConcurrentQueue<WatchPhotoRead> _records = new();

    /// <summary>One in which nothing moved yet and the finder finds these.</summary>
    /// <param name="limits">What the looking may use; left out, what the program comes with.</param>
    /// <param name="boxes">What the finder finds on every photo.</param>
    public JudgeRig(WakeLimits? limits = null, params SpottedBox[] boxes) => Follow = new FollowRig(most: limits,
        realPhoto: true, recordTestRead: _records.Enqueue, judge: rig =>
        {
            Finder = new PretendSpotter(rig.Clock) { Boxes = boxes };
            Book = new StillBook(Finder, new LocalTracker(new TrackLimits(), rig.Clock));
            return new PhotoJudge(Book, SpotLimits.Default, new AwakeLog(rig.Log), rig.Clock);
        });

    /// <summary>The watch, its camera and its reader.</summary>
    public FollowRig Follow { get; }

    /// <summary>What finds people.</summary>
    public PretendSpotter Finder { get; private set; } = null!;

    /// <summary>What was found on each photo.</summary>
    public StillBook Book { get; private set; } = null!;

    /// <summary>What was found and read of each photo, in order.</summary>
    public IReadOnlyCollection<WatchPhotoRead> Records => _records;

    /// <summary>The verdicts a person who tests it is given, in order.</summary>
    public IReadOnlyList<WatchVerdict> Verdicts =>
        [.. _records.Select(record => record.Verdict).OfType<WatchVerdict>()];

    /// <summary>The verdicts in the log, in order.</summary>
    public IReadOnlyList<string> Logged =>
    [
        .. Follow.Rig.Log.Lines.Select(line => line.Text)
            .Where(line => line.StartsWith("Who is in the photo", StringComparison.Ordinal))
    ];

    /// <summary>
    /// One look, and all that is told of it. It ends in the log before the last line is told, so that is waited for.
    /// </summary>
    /// <param name="told">How many lines the person reads by then.</param>
    public async Task LookUntilToldAsync(int told)
    {
        Follow.Rig.MoveAfterSeconds(3);
        await Follow.Rig.UntilAsync(() => Follow.Rig.Told.Count >= told, $"Line {told}");
    }

    /// <summary>
    /// One look that tells the person something, and all that comes of it. It is the last one, since the watch ends
    /// with it.
    /// </summary>
    public async Task LookToTheEndAsync()
    {
        await Follow.LookAsync("told");
        // The log has that line before the look is over. With no more news to come, the watch finishes it and ends.
        Follow.Rig.Watch.HearTheEnd();
        await Follow.Rig.UntilAsync(() => Follow.Rig.Watch.Condition is WatchCondition.Off, "The end of the look");
    }

    /// <summary>How many pictures went out with this request.</summary>
    public int CountPictures(int request) => Follow.Reader.Asks[request].Messages
        .SelectMany(message => message.Contents).OfType<DataContent>().Count();

    /// <summary>Lets it go.</summary>
    public ValueTask DisposeAsync() => Follow.DisposeAsync();
}

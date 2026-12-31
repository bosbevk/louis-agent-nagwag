using System.Collections.Concurrent;
using Nagwag.Packs.Watch.Movements.Looking;
using Nagwag.Packs.Watch.Movements.Recording;
using Nagwag.Packs.Watch.Movements.Waking;
using Nagwag.Packs.Watch.Movements.Waking.Following.Actions;
using Nagwag.Packs.Watch.Movements.Waking.Following.Judging;
using Nagwag.Packs.Watch.Movements.Waking.Following.Packets;
using Nagwag.Packs.Watch.Movements.Waking.Lines;
using Nagwag.Packs.Watch.Movements.Waking.Taking.Packets.Presence;
using Nagwag.Packs.Watch.Noticing.State;
using Nagwag.Packs.Watch.Photos;
using Nagwag.Packs.Watch.Reading.Doing;

namespace Nagwag.Packs.Watch.Tests.Movements.Waking.Following.Packets;

/// <summary>A whole watch whose ordinary look is followed by a burst, with a detector the test plays.</summary>
internal sealed class PacketBurstRig : IAsyncDisposable
{
    /// <summary>How long the next ordinary look waits, a length nothing else here uses.</summary>
    public const int LaterSeconds = 37;

    /// <summary>What the reader answers about a packet.</summary>
    public const string Sits = """{"steps":[],"now":"sits","seen":"clear"}""";

    private const string BurstLine = "The burst of stills after the photo of ";

    private static readonly TimeSpan HalfSecond = TimeSpan.FromMilliseconds(500);

    private readonly ConcurrentQueue<EyePhoto> _observed = new();
    private readonly ConcurrentQueue<WatchPhotoRead> _records = new();
    private int _slots;

    /// <summary>One in which nothing moved yet.</summary>
    /// <param name="checkpoints">The most packets of a burst.</param>
    /// <param name="freshFor">How long a sighting stands, in seconds.</param>
    /// <param name="turnSeconds">The longest a turn may take, and the stills of a burst with it.</param>
    /// <param name="judge">What has a person finder look first; left out, the reader looks alone.</param>
    public PacketBurstRig(int checkpoints = 3, int freshFor = 300, int turnSeconds = 60,
        Func<AwakeRig, PhotoJudge>? judge = null)
    {
        var limits = WakeLimits.Default with
        {
            ReadVisitActions = true,
            NextLookAfter = TimeSpan.FromSeconds(LaterSeconds),
            TurnTime = TimeSpan.FromSeconds(turnSeconds)
        };
        var input = new DesktopPacketInput(checkpoints, TimeSpan.FromSeconds(freshFor), (photo, stop) =>
        {
            _observed.Enqueue(photo);
            return Detector(photo, stop);
        });
        Follow = new FollowRig(most: limits, realPhoto: true, recordTestRead: _records.Enqueue, packetInput: input,
            judge: judge);
    }

    /// <summary>The watch, its camera and its reader.</summary>
    public FollowRig Follow { get; }

    /// <summary>What the detector says of a still; a person, until a test says otherwise.</summary>
    public Func<EyePhoto, CancellationToken, Task<VisitSubject>> Detector { get; set; } =
        (_, _) => Task.FromResult(VisitSubject.Person);

    /// <summary>The stills the detector was asked about, in order.</summary>
    public IReadOnlyList<EyePhoto> Observed => [.. _observed];

    /// <summary>What came of each packet the reader was asked about.</summary>
    public IReadOnlyList<WatchPhotoRead> Packets => [.. _records.Where(record => record.Action is not null)];

    /// <summary>The log's lines of a burst's end, each without the time it begins with.</summary>
    public IReadOnlyList<string> Ends =>
    [
        .. Follow.Rig.Log.Lines.Select(line => line.Text)
            .Where(line => line.StartsWith(BurstLine, StringComparison.Ordinal))
            .Select(line => line[(line.IndexOf(" ended", StringComparison.Ordinal) + 1)..])
    ];

    /// <summary>The token the newest request to the reader was given.</summary>
    public CancellationToken NewestAsk => Follow.Reader.Asks[^1].Stop;

    /// <summary>Has something move, and waits until the ordinary look for it has ended.</summary>
    public async Task MoveAsync()
    {
        Follow.Rig.Watch.Hear(SensorsNow.Notices);
        await Follow.LookAsync();
    }

    /// <summary>Lets this many half seconds pass, each once the burst waits for its next still.</summary>
    public async Task PassAsync(int slots)
    {
        for (var slot = 0; slot < slots; slot++)
        {
            await UntilPausedAsync();
            _slots++;
            Follow.Rig.Clock.Advance(HalfSecond);
        }
    }

    /// <summary>Waits until the newest still has its place and the burst waits for the next one.</summary>
    public Task UntilPausedAsync() =>
        Follow.Rig.UntilAsync(() => Follow.Rig.Clock.CountSet(HalfSecond) > _slots, $"Still {_slots + 1}");

    /// <summary>Waits until the reader was asked this often, the ordinary looks counted in.</summary>
    public Task UntilAskedAsync(int times) =>
        Follow.Rig.UntilAsync(() => Follow.Reader.Asks.Count >= times, $"Request {times} to the reader");

    /// <summary>Waits until the watch has set its next ordinary look and no burst runs beside it any more.</summary>
    public async Task UntilBackAsync()
    {
        await Follow.Rig.UntilLookIsSetAsync(LaterSeconds);
        await Follow.Rig.UntilAsync(() => Follow.Story.Pace.Burst is null, "The end of the burst");
    }

    /// <summary>Waits until a burst's end stands in the log.</summary>
    public Task UntilEndedAsync() => Follow.Rig.UntilAsync(() => Ends.Count > 0, "The burst's end in the log");

    /// <summary>What connects bursts to this same watch, made again with these limits and maybe a detector.</summary>
    public AwakePackets MakePackets(WakeLimits limits, bool hasDetector, Quietness quiet, CancellationToken stop)
    {
        var rig = Follow.Rig;
        var log = new AwakeLog(rig.Log);
        var input = new DesktopPacketInput(1, TimeSpan.FromSeconds(5), Detector);
        var parts = new AwakeParts(rig, rig.Turn, rig.Hold, rig.Offered, CanLook: true, log, rig.Lines, rig.People,
            Story: Follow.Story)
        {
            PacketInput = hasDetector ? input : null
        };
        var visit = new VisitBook(limits, AwakeRig.Both, rig.Clock, () => { });
        var teller = new AwakeTeller(parts, visit, limits, rig.Clock, () => false);
        var action = new VisitAction(parts, limits, DoingLimits.Watch, rig.Clock);
        return new AwakePackets(parts, limits, rig.Clock, quiet, teller, action, stop);
    }

    /// <summary>Lets it go.</summary>
    public ValueTask DisposeAsync() => Follow.DisposeAsync();
}

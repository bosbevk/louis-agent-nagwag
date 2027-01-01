using System.Collections.Concurrent;
using Nagwag.Packs.Watch.Movements.Recording;
using Nagwag.Packs.Watch.Movements.Waking;
using Nagwag.Packs.Watch.Movements.Waking.Following.Judging;
using Nagwag.Packs.Watch.Movements.Waking.Taking.Packets.Presence;
using Nagwag.Packs.Watch.Noticing.State;
using Nagwag.Packs.Watch.Photos.Streaming;
using Nagwag.Packs.Watch.Tests.Photos.Streaming;

namespace Nagwag.Packs.Watch.Tests.Movements.Waking.Following.Packets.Streamed;

/// <summary>A whole watch that follows the photos an Eye takes every half second.</summary>
internal sealed class StreamRig : IAsyncDisposable
{
    /// <summary>How long the next ordinary look waits, a length nothing else here uses.</summary>
    public const int LaterSeconds = 97;

    private const string BurstLine = "The burst of stills after the photo of ";

    private static readonly TimeSpan HalfSecond = TimeSpan.FromMilliseconds(500);

    private readonly ConcurrentQueue<WatchPhotoRead> _records = new();

    /// <summary>One in which nothing moved yet.</summary>
    /// <param name="isFast">Whether the person switched the fast photos on.</param>
    /// <param name="atOnce">How many packets the model reads at once.</param>
    /// <param name="detector">What looks at each photo as it comes; left out, nothing does.</param>
    /// <param name="readsAll">Whether the packets that waited are read after the photos too.</param>
    /// <param name="judge">What has a person finder look before the model; left out, the model looks alone.</param>
    /// <param name="wordsWithin">How many seconds the program waits for the AI's words; left out, none.</param>
    /// <param name="asksHands">Whether a look may ask about somebody's hands as well.</param>
    /// <param name="change">What else a test sets of what the looking may use.</param>
    public StreamRig(bool isFast = true, int atOnce = 1, DesktopPacketInput? detector = null,
        Func<AwakeRig, PhotoJudge>? judge = null, bool readsAll = false, bool asksHands = true,
        int wordsWithin = 0, Func<WakeLimits, WakeLimits>? change = null)
    {
        var limits = WakeLimits.Default with
        {
            FastPhotos = isFast,
            PacketsAtOnce = atOnce,
            ReadsEveryPacket = readsAll,
            HandsEvery = asksHands ? WakeLimits.Default.HandsEvery : TimeSpan.Zero,
            NextLookAfter = TimeSpan.FromSeconds(LaterSeconds)
        };
        if (change is not null) limits = change(limits);
        Follow = new FollowRig(wordsWithin, most: limits, realPhoto: true, recordTestRead: _records.Enqueue,
            packetInput: detector,
            judge: judge, stream: Open);
        Queue.Still = Follow.Camera.Still;
    }

    /// <summary>The watch, its camera for single photos and its reader.</summary>
    public FollowRig Follow { get; }

    /// <summary>The Eye's queue.</summary>
    public StagedQueue Queue { get; private set; } = null!;

    /// <summary>What came of each packet the reader was asked about.</summary>
    public IReadOnlyList<WatchPhotoRead> Packets => [.. _records.Where(record => record.Action is not null)];

    /// <summary>The log's lines about the stream and its end.</summary>
    public IReadOnlyList<string> Lines => [.. Follow.Rig.Log.Lines.Select(line => line.Text)];

    /// <summary>How the streams ended, each without the time it begins with.</summary>
    public IReadOnlyList<string> Ends =>
    [
        .. Lines.Where(line => line.StartsWith(BurstLine, StringComparison.Ordinal) && line.Contains(" ended"))
            .Select(line => line[(line.IndexOf(" ended", StringComparison.Ordinal) + 1)..])
    ];

    /// <summary>Has something move, and waits until the ordinary look for it has ended.</summary>
    public async Task MoveAsync()
    {
        Follow.Rig.Watch.Hear(SensorsNow.Notices);
        await Follow.LookAsync().ConfigureAwait(false);
    }

    /// <summary>The Eye takes this many photos, one each half second, and each is read before the next.</summary>
    public async Task TakeAsync(int photos)
    {
        for (var photo = 0; photo < photos; photo++) await PassAsync(() => Queue.Take()).ConfigureAwait(false);
    }

    /// <summary>Half a second passes once the queue's reader waits, and it has read again after it.</summary>
    /// <param name="before">What happens at the Eye right before; left out, nothing does.</param>
    public async Task PassAsync(Action? before = null)
    {
        var clock = Follow.Rig.Clock;
        await Follow.Rig.UntilAsync(() => clock.Runs(HalfSecond), "The pause of the queue's reader")
            .ConfigureAwait(false);
        var pauses = clock.CountSet(HalfSecond);
        before?.Invoke();
        clock.Advance(HalfSecond);
        await Follow.Rig.UntilAsync(() => clock.CountSet(HalfSecond) > pauses, "The next pause")
            .ConfigureAwait(false);
    }

    /// <summary>Waits until the reader was asked this often, the ordinary look counted in.</summary>
    public Task UntilAskedAsync(int times) =>
        Follow.Rig.UntilAsync(() => Follow.Reader.Asks.Count >= times, $"Request {times} to the reader");

    /// <summary>Waits until a movement stands in line for the model that reads another one's packet.</summary>
    public Task UntilInLineAsync() =>
        Follow.Rig.UntilAsync(() => Follow.Rig.PacketTurns.InLine > 0, "A movement in line for the model");

    /// <summary>Waits until so many packets were read.</summary>
    public Task UntilReadAsync(int packets) =>
        Follow.Rig.UntilAsync(() => Packets.Count >= packets, $"Packet {packets}");

    /// <summary>Waits until no more photos of a stream come, though a model may still read some.</summary>
    public Task UntilOverAsync() =>
        Follow.Rig.UntilAsync(() => Follow.Story.Pace.Burst is null, "The end of the stream");

    /// <summary>The sensors go quiet, and stay so until no more photos come.</summary>
    public Task EndBySensorsAsync()
    {
        Follow.Rig.Watch.Hear(SensorsNow.Nothing);
        return PassUntilOverAsync();
    }

    /// <summary>Lets time pass until no more photos come.</summary>
    public async Task PassUntilOverAsync()
    {
        var tries = 0;
        while (Follow.Story.Pace.Burst is not null && tries++ < 400)
        {
            Follow.Rig.Clock.Advance(TimeSpan.FromMilliseconds(100));
            await Task.Delay(TimeSpan.FromMilliseconds(5)).ConfigureAwait(false);
        }

        await UntilOverAsync().ConfigureAwait(false);
    }

    /// <summary>Waits until so many streams were read to the end too, which their line in the log says.</summary>
    public Task UntilEndsAsync(int streams) =>
        Follow.Rig.UntilAsync(() => Ends.Count >= streams, $"The line of stream {streams}");

    /// <summary>Lets it go.</summary>
    public ValueTask DisposeAsync() => Follow.DisposeAsync();

    private StreamSource Open(AwakeRig rig)
    {
        Queue = new StagedQueue(rig.Clock);
        return Queue.Source;
    }
}

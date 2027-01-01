using System.Collections.Concurrent;
using Nagwag.Devices.Contract.Kept;
using Nagwag.Packs.Watch.Photos;
using Nagwag.Packs.Watch.Photos.Streaming;
using Nagwag.Packs.Watch.Photos.Streaming.Reading;
using Nagwag.Packs.Watch.Tests.Photos.Asking;
using Nagwag.Testing.Clocks;

namespace Nagwag.Packs.Watch.Tests.Photos.Streaming;

/// <summary>
/// An Eye's queue on a clock the test moves. The test says when a photo is taken, what the Eye answers an ask for the
/// watch, and when a line breaks.
/// </summary>
internal sealed class StagedQueue(DeadlineClock clock)
{
    /// <summary>How long a reader waits before it looks again, and before it opens a lost line again.</summary>
    private static readonly TimeSpan[] Pauses = [TimeSpan.FromMilliseconds(500), TimeSpan.FromSeconds(1)];

    private static readonly TimeSpan HalfSecond = TimeSpan.FromMilliseconds(500);
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(20);

    private readonly Lock _gate = new();
    private readonly List<StreamPart> _parts = [];
    private StartName _start = StartName.New();
    private long _place;
    private long _numbers;
    private int _asks;
    private int _reads;
    private int _opened;

    /// <summary>The picture of each photo.</summary>
    public byte[] Still { get; set; } = StagedCamera.Picture;

    /// <summary>What the Eye answers an ask for the watch; none, and its camera may stay open.</summary>
    public StreamTrouble? Says { get; set; }

    /// <summary>Whether every word with the Eye fails.</summary>
    public bool IsCut { get; set; }

    /// <summary>Whether every read hangs until it is given up.</summary>
    public bool Hangs { get; set; }

    /// <summary>Whether the Eye's program is older, so what it says of its photos can't be read.</summary>
    public bool IsOlder { get; set; }

    /// <summary>How long each read is on its way.</summary>
    public TimeSpan ReadTakes { get; set; }

    /// <summary>
    /// The place of a photo whose strip isn't drawn yet, so a read ends before it; none while each has its own.
    /// </summary>
    public long? WithoutStrip { get; set; }

    /// <summary>How often the watch was asked for.</summary>
    public int Asks => Volatile.Read(ref _asks);

    /// <summary>How often the queue was read.</summary>
    public int Reads => Volatile.Read(ref _reads);

    /// <summary>The places of the photos that were sent over a line, each as often as it was.</summary>
    public ConcurrentQueue<long> Sent { get; } = new();

    /// <summary>How many lines were opened.</summary>
    public int Opened => Volatile.Read(ref _opened);

    /// <summary>The Eye as the watch reaches it.</summary>
    public StreamSource Source => new(OpenAsync, () => Interlocked.Increment(ref _numbers));

    /// <summary>The Eye takes so many photos now.</summary>
    public void Take(int photos = 1)
    {
        lock (_gate)
        {
            for (var photo = 0; photo < photos; photo++)
            {
                var number = new KeptNumber(_start, ++_place);
                var takenAt = clock.GetUtcNow() + TimeSpan.FromMilliseconds(photo);
                _parts.Add(StreamPart.Of(number, new EyePhoto(Still, "") { TakenAt = takenAt }, TimeSpan.Zero));
            }
        }
    }

    /// <summary>The Eye has no photo for so many numbers, for this reason.</summary>
    public void Miss(int photos, GapReason why)
    {
        lock (_gate)
        {
            var first = new KeptNumber(_start, _place + 1);
            _place += photos;
            _parts.Add(StreamPart.Of(new KeptGap(first, new KeptNumber(_start, _place), why)));
        }
    }

    /// <summary>The Eye is started again: its queue is empty and its numbers begin at 1.</summary>
    public void Restart()
    {
        lock (_gate)
        {
            _parts.Clear();
            (_start, _place) = (StartName.New(), 0);
        }
    }

    /// <summary>
    /// Lets this many half seconds pass, each once the reader waits. Before each the test may do something, such as
    /// taking a photo.
    /// </summary>
    public async Task PassAsync(int halfSeconds, Action? before = null)
    {
        for (var passed = 0; passed < halfSeconds; passed++)
        {
            await UntilPausedAsync().ConfigureAwait(false);
            before?.Invoke();
            clock.Advance(HalfSecond);
        }

        await UntilPausedAsync().ConfigureAwait(false);
    }

    /// <summary>Waits until the reader waits for its next look.</summary>
    private async Task UntilPausedAsync()
    {
        using var over = new CancellationTokenSource(Patience);
        while (!Pauses.Any(clock.Runs))
            await Task.Delay(TimeSpan.FromMilliseconds(2), over.Token).ConfigureAwait(false);
    }

    private Task<IWatchLine> OpenAsync(CancellationToken ending)
    {
        Interlocked.Increment(ref _opened);
        return IsCut ? throw new HttpRequestException() : Task.FromResult<IWatchLine>(new Line(this, clock));
    }

    /// <summary>At most four photos or gaps after this number, as the Eye gives them.</summary>
    private KeptGroup Read(KeptNumber? after)
    {
        lock (_gate)
        {
            var from = after?.Start == _start ? Math.Min(after.Place, _place) : 0;
            var before = WithoutStrip ?? long.MaxValue;
            StreamPart[] parts =
            [
                .. _parts.Where(part => part.Last.Place > from && part.Number.Place < before).Take(4)
                    .Select(part => CutTo(part, from) with { Age = AgeOf(part) })
            ];
            foreach (var part in parts.Where(part => part.Photo is not null)) Sent.Enqueue(part.Number.Place);
            var upTo = parts is [.., var last] ? last.Last.Place : from;
            return new KeptGroup(_start, parts, upTo == 0 ? null : new KeptNumber(_start, upTo));
        }
    }

    /// <summary>What of this part comes after the place, since a read may begin in the middle of a gap.</summary>
    private static StreamPart CutTo(StreamPart part, long from) => part.Number.Place > from
        ? part
        : part with { Number = new KeptNumber(part.Number.Start, from + 1), Missing = part.Last.Place - from };

    /// <summary>How old the photo is as it is read. One of a moment ahead, as several at once are, is new.</summary>
    private TimeSpan AgeOf(StreamPart part) =>
        part.Photo?.TakenAt is { } at && clock.GetUtcNow() > at ? clock.GetUtcNow() - at : TimeSpan.Zero;

    /// <summary>One connection to it.</summary>
    private sealed class Line(StagedQueue queue, DeadlineClock clock) : IWatchLine
    {
        /// <inheritdoc />
        public Task<StreamTrouble?> AskAsync(CancellationToken ending)
        {
            Interlocked.Increment(ref queue._asks);
            return queue.IsCut ? throw new HttpRequestException() : Task.FromResult(queue.Says);
        }

        /// <inheritdoc />
        public async Task<KeptGroup> ReadAsync(KeptNumber? after, CancellationToken ending)
        {
            Interlocked.Increment(ref queue._reads);
            if (queue.IsCut) throw new HttpRequestException();
            if (queue.IsOlder) throw new OlderEyeException();
            if (queue.Hangs) await Task.Delay(Timeout.InfiniteTimeSpan, ending).ConfigureAwait(false);
            if (queue.ReadTakes > TimeSpan.Zero)
                await Task.Delay(queue.ReadTakes, clock, ending).ConfigureAwait(false);
            return queue.Read(after);
        }

        /// <inheritdoc />
        public Task<KeptGroup> FindEndAsync(StartName start, CancellationToken ending) =>
            ReadAsync(new KeptNumber(start, long.MaxValue), ending);

        /// <inheritdoc />
        public ValueTask DisposeAsync() => ValueTask.CompletedTask;
    }
}

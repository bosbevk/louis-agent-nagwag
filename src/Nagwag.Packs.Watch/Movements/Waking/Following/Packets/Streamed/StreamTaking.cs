using System.Threading.Channels;
using Nagwag.Packs.Watch.Movements.Holding;
using Nagwag.Packs.Watch.Movements.Keeping;
using Nagwag.Packs.Watch.Movements.Waking.Taking.Packets;
using Nagwag.Packs.Watch.Movements.Waking.Taking.Packets.Streamed;
using Nagwag.Packs.Watch.Photos;
using Nagwag.Packs.Watch.Photos.Losing;
using Nagwag.Packs.Watch.Photos.Streaming;
using Nagwag.Packs.Watch.Photos.Streaming.Following;

namespace Nagwag.Packs.Watch.Movements.Waking.Following.Packets.Streamed;

/// <summary>
/// Takes in the photos of one movement: each is stored first, and only then goes to the looks, the detector and the
/// packets. What the Eye lost is counted.
/// </summary>
/// <param name="parts">The host, and what each photo goes through.</param>
/// <param name="offer">What the movement goes by.</param>
/// <param name="burst">What ends it, and where the counts are kept.</param>
/// <param name="waiting">Where the packets go.</param>
/// <param name="stills">Where the detector finds the photos; none where there is no detector.</param>
/// <param name="canRead">Whether a model can be asked about a packet now.</param>
/// <param name="clock">The time.</param>
internal sealed class StreamTaking(AwakeParts parts, PacketOffer offer, PacketBurst burst, WaitingPackets waiting,
    ChannelWriter<EyePhoto>? stills, Func<bool> canRead, TimeProvider clock)
{
    private readonly PassedPhotos _passed = parts.Passed;
    private readonly PacketMaker _maker = new();

    /// <summary>How often the person finder gets a photo, which is enough to see which way somebody goes.</summary>
    private static readonly TimeSpan FindEvery = TimeSpan.FromSeconds(1);

    private DateTimeOffset? _foundAt;

    /// <summary>Has the person finder look at a photo beside all else; none where there is no finder.</summary>
    public Action<EyePhoto>? Find { get; init; }

    /// <summary>What the camera didn't give before its first photo, mostly as it was still opening.</summary>
    private readonly List<StreamPart> _opening = [];

    /// <summary>Takes the photos in until they are over, the rest of the Eye's queue too.</summary>
    /// <param name="stream">The Eye's queue.</param>
    /// <param name="instead">Hears when the Eye gives no such photos.</param>
    public async Task RunAsync(EyePhotoStream stream, SinglePhotosInstead instead)
    {
        _passed.Losses.BeginTaking();
        var run = new StreamRun(CheckAsync, HearAsync, burst.Tally.NotePassedOver, MayMiss, offer.EventAt,
            offer.QuietChanges);
        try
        {
            var trouble = await stream.RunAsync(run, burst.StillsEnd, burst.Cut).ConfigureAwait(false);
            if (trouble is StreamTrouble.AnotherEye)
            {
                // Another Eye's chat isn't this one, so nothing more is paid for either.
                await burst.EndAllAsync(PacketEnd.AnotherEye).ConfigureAwait(false);
                return;
            }

            if (trouble is not { } why || burst.StillsEnd.IsCancellationRequested) return;

            var isWanted = !offer.SensorsSaySoNobodyMoves();
            // A camera that never opened while somebody was there lost what it was asked for.
            if (isWanted) TakeOpeningAsLost();
            instead.Begin(why, isWanted);
            await burst.EndStillsAsync(PacketEnd.NoStill).ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (burst.Cut.IsCancellationRequested)
        {
            // Quiet or the end of the chat. Nothing more of it comes in.
        }
        finally
        {
            // Before the reads go on, or a look would wait for a still that never comes.
            burst.Stills.End();
            stills?.TryComplete();
            foreach (var part in _opening) burst.Tally.NotePassedOver(part.Missing);
            if (!burst.Stop.IsCancellationRequested && _maker.Finish() is { } last) Leave(last);
            waiting.Complete();
            _passed.Losses.EndTaking();
        }
    }

    /// <summary>Says what stands against asking the Eye now.</summary>
    private async Task<StreamTrouble?> CheckAsync(CancellationToken stop)
    {
        if (!canRead()) await burst.EndStillsAsync(PacketEnd.NotReadable).ConfigureAwait(false);

        var guard = new PhotoAttempt(parts.Hold, () => offer.Quiet.IsCancellationRequested);
        if (await guard.MayAskAsync(stop).ConfigureAwait(false))
            return burst.StillsEnd.IsCancellationRequested ? StreamTrouble.NotAllowed : null;

        return guard.Hold switch
        {
            PhotoHold.AnotherEye => StreamTrouble.AnotherEye,
            PhotoHold.HealthUnread or PhotoHold.OpeningUnread => StreamTrouble.EyeLost,
            _ => StreamTrouble.NotAllowed
        };
    }

    /// <summary>
    /// Takes in the next photo, or that the Eye has none at a number, which never means that nobody was there.
    /// </summary>
    private async Task HearAsync(StreamPart part)
    {
        if (part.Photo is not { AskedAt: { } since, TakenAt: { } takenAt } photo)
        {
            if (!burst.HasBegun && part.ToLoss(default).Cause is LossCause.Camera) _opening.Add(part);
            else NoteLost(part);
            return;
        }

        if (!await _passed.StoreAsync(photo, offer.QuietChanges, burst.Cut).ConfigureAwait(false))
        {
            burst.Tally.NotePassedOver(1);
            await burst.CutOffAsync().ConfigureAwait(false);
            return;
        }

        if (!burst.HasBegun) burst.Begin();
        burst.Tally.NoteStill();
        // Stored it is either way, but after a stop nobody looks at it any more.
        if (burst.Stop.IsCancellationRequested) return;

        burst.Stills.Add(photo, clock.GetUtcNow() - clock.GetElapsedTime(since));
        stills?.TryWrite(photo);
        // Before anything is asked of a packet, whose reader waits for its newest photo alone.
        if (_foundAt is not { } last || (takenAt - last).Duration() >= FindEvery)
        {
            _foundAt = takenAt;
            Find?.Invoke(photo);
        }

        if (_maker.Take(photo, takenAt) is { } packet) Leave(packet);
    }

    /// <summary>Photos the Eye took and never gave are lost, unless quiet came since.</summary>
    private void NoteLost(StreamPart part) => _passed.Quiet.TryDo(offer.QuietChanges, () =>
    {
        burst.Tally.NoteMissing(part.Missing, part.Why);
        _passed.Losses.NoteTaken(part.Missing);
        _passed.NoteLost(part.ToLoss(clock.GetUtcNow()));
    });

    /// <summary>Photos may be lost that nobody can count.</summary>
    private void MayMiss(LossCause why) => _passed.Quiet.TryDo(offer.QuietChanges,
        () => _passed.NoteLost(new PhotoLoss(why, 0, clock.GetUtcNow(), TimeSpan.Zero)));

    /// <summary>The camera gave nothing at all, so that wasn't its opening.</summary>
    private void TakeOpeningAsLost()
    {
        if (burst.HasBegun) return;

        foreach (var part in _opening) NoteLost(part);
        _opening.Clear();
    }

    private void Leave(VisitPacket packet) => burst.Tally.NoteLeftOut(waiting.Put(packet));
}

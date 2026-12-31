using System.Threading.Channels;

namespace Nagwag.Packs.Watch.Movements.Waking.Taking.Packets.Streamed;

/// <summary>
/// The one packet that waits while a model reads another. A newer one joins it, thinned to a packet's size, so a slow
/// model reads of all the time that passed and always has the newest photo.
/// </summary>
internal sealed class WaitingPacket
{
    private readonly Lock _gate = new();

    /// <summary>Rings when a packet waits. One ring is enough for any number of them.</summary>
    private readonly Channel<bool> _rings = Channel.CreateBounded<bool>(
        new BoundedChannelOptions(1) { FullMode = BoundedChannelFullMode.DropWrite, SingleReader = true });

    private VisitPacket? _waiting;

    /// <summary>
    /// Leaves a packet for the reader. How many photos were left out to make room for it, so they can be counted.
    /// </summary>
    public int Put(VisitPacket packet)
    {
        int leftOut;
        lock (_gate) (_waiting, leftOut) = _waiting is { } before ? Join(before, packet) : (packet, 0);
        _rings.Writer.TryWrite(true);
        return leftOut;
    }

    /// <summary>No packet comes any more. The one that waits is still handed out.</summary>
    public void Complete() => _rings.Writer.TryComplete();

    /// <summary>
    /// Waits until a packet waits, and leaves it, so newer ones can still join it. False once none comes any more.
    /// </summary>
    public async Task<bool> HasOneAsync(CancellationToken stop) =>
        await _rings.Reader.WaitToReadAsync(stop).ConfigureAwait(false);

    /// <summary>The packet that waits, as soon as there is one; none once no more come.</summary>
    public async Task<VisitPacket?> TakeAsync(CancellationToken stop)
    {
        while (await _rings.Reader.WaitToReadAsync(stop).ConfigureAwait(false))
        {
            _rings.Reader.TryRead(out _);
            if (TakeNow() is { } packet) return packet;
        }

        return TakeNow();
    }

    /// <summary>The packet that waits now, or none.</summary>
    public VisitPacket? TakeNow()
    {
        lock (_gate)
        {
            var packet = _waiting;
            _waiting = null;
            return packet;
        }
    }

    /// <summary>One packet of the two, with a few of the earlier photos of both and the newest one whole.</summary>
    private static (VisitPacket Joined, int LeftOut) Join(VisitPacket before, VisitPacket packet)
    {
        // The photo that closed the one is the first of the other.
        VisitPhoto[] earlier =
        [
            .. before.Earlier.OfType<VisitPhoto>().Append(before.Current)
                .Concat(packet.Earlier.OfType<VisitPhoto>()).DistinctBy(photo => photo.Number)
        ];
        var kept = EvenPick.Of(earlier, PacketMaker.Places);
        return (packet with { Earlier = kept }, earlier.Length - kept.Count);
    }
}

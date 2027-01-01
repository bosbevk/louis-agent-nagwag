using System.Threading.Channels;

namespace Nagwag.Packs.Watch.Movements.Waking.Taking.Packets.Streamed;

/// <summary>
/// The packets that wait while a model reads another. The newest is always handed out first, so the watch is never
/// behind, and the older ones follow while there is time.
/// </summary>
internal sealed class WaitingPackets
{
    /// <summary>How many may wait, a minute of photos, so the memory they take never grows past that.</summary>
    public const int Most = 20;

    private readonly Lock _gate = new();

    /// <summary>
    /// Rings when a packet comes, for everybody who waits. One ring is enough for any number of them.
    /// </summary>
    private readonly Channel<bool> _rings = Channel.CreateBounded<bool>(
        new BoundedChannelOptions(1) { FullMode = BoundedChannelFullMode.DropWrite });

    /// <summary>Those that wait, the oldest first.</summary>
    private readonly List<VisitPacket> _waiting = [];

    /// <summary>Whether a packet waits now.</summary>
    public bool HasOne
    {
        get
        {
            lock (_gate) return _waiting.Count > 0;
        }
    }

    /// <summary>
    /// Leaves a packet for the reader. With too many, the two oldest become one, and it gives the photos that were left
    /// out for that.
    /// </summary>
    public IReadOnlyList<VisitPhoto> Put(VisitPacket packet)
    {
        IReadOnlyList<VisitPhoto> leftOut = [];
        lock (_gate)
        {
            _waiting.Add(packet);
            if (_waiting.Count > Most)
            {
                (_waiting[1], leftOut) = Join(_waiting[0], _waiting[1]);
                _waiting.RemoveAt(0);
            }
        }

        _rings.Writer.TryWrite(true);
        return leftOut;
    }

    /// <summary>No packet comes any more. Those that wait are still handed out.</summary>
    public void Complete() => _rings.Writer.TryComplete();

    /// <summary>
    /// Waits until a packet waits, and leaves it, so a newer one can still go before it. False once none waits and
    /// none comes any more.
    /// </summary>
    public async Task<bool> HasOneAsync(CancellationToken stop)
    {
        while (!HasOne)
        {
            if (!await _rings.Reader.WaitToReadAsync(stop).ConfigureAwait(false)) return HasOne;

            _rings.Reader.TryRead(out _);
        }

        return true;
    }

    /// <summary>The newest packet that waits now, or none.</summary>
    public VisitPacket? TakeNow()
    {
        lock (_gate)
        {
            if (_waiting is not [.., var newest]) return null;

            _waiting.RemoveAt(_waiting.Count - 1);
            return newest;
        }
    }

    /// <summary>
    /// The photos are over, so only the newest whole packet stays, and the short one that came after it. Gives the
    /// older ones, which are let go.
    /// </summary>
    public IReadOnlyList<VisitPacket> KeepTheNewest()
    {
        lock (_gate)
        {
            var old = Math.Max(0, _waiting.Count - (_waiting is [.., { IsFinalCheck: true }] ? 2 : 1));
            VisitPacket[] letGo = [.. _waiting.Take(old)];
            _waiting.RemoveRange(0, old);
            return letGo;
        }
    }

    /// <summary>One packet of the two, with a few of the earlier photos of both and the newest one whole.</summary>
    private static (VisitPacket Joined, IReadOnlyList<VisitPhoto> LeftOut) Join(VisitPacket before, VisitPacket packet)
    {
        // The photo that closed the one is the first of the other.
        VisitPhoto[] earlier =
        [
            .. before.Earlier.OfType<VisitPhoto>().Append(before.Current)
                .Concat(packet.Earlier.OfType<VisitPhoto>()).DistinctBy(photo => photo.Number)
        ];
        var kept = EvenPick.ByTime(earlier, PacketMaker.Places);
        return (packet with { Earlier = kept }, [.. earlier.Except(kept)]);
    }
}

using System.Threading.Channels;

namespace Nagwag.Packs.Watch.Movements.Waking.Taking.Packets.Streamed;

/// <summary>
/// The packets that wait while a model reads another. The newest is always handed out first, so the watch is never
/// behind, and the older ones follow while there is time.
/// </summary>
/// <param name="strip">
/// What two of them have to fit in to become one as soon as more than two wait; none, and only a minute of them is too
/// many.
/// </param>
internal sealed class WaitingPackets(StripRoom? strip = null)
{
    /// <summary>How many may wait, a minute of photos, so the memory they take never grows past that.</summary>
    public const int Most = 20;

    /// <summary>How many wait before older ones become one where they fit in a strip.</summary>
    private const int MostApart = 2;

    private readonly Lock _gate = new();

    /// <summary>
    /// Rings when a packet comes, for everybody who waits. One ring is enough for any number of them.
    /// </summary>
    private readonly Channel<bool> _rings = Channel.CreateBounded<bool>(
        new BoundedChannelOptions(1) { FullMode = BoundedChannelFullMode.DropWrite });

    /// <summary>Those that wait, the oldest first.</summary>
    private readonly List<VisitPacket> _waiting = [];

    /// <summary>
    /// The numbers of the photos that close a packet. Each goes to the model with that one, so the packet after it
    /// needn't show it again.
    /// </summary>
    private readonly HashSet<int> _closing = [];

    /// <summary>Whether a packet waits now.</summary>
    public bool HasOne
    {
        get
        {
            lock (_gate) return _waiting.Count > 0;
        }
    }

    /// <summary>
    /// Leaves a packet for the reader. With too many, two of the oldest become one, and it gives the photos that were
    /// left out for that.
    /// </summary>
    public IReadOnlyList<VisitPhoto> Put(VisitPacket packet)
    {
        IReadOnlyList<VisitPhoto> leftOut;
        lock (_gate)
        {
            _closing.Add(packet.Current.Number);
            _waiting.Add(packet);
            leftOut = JoinInAStrip();
            if (_waiting.Count > Most) leftOut = [.. leftOut, .. JoinTheOldest()];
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

    /// <summary>
    /// The two oldest become one that fits in a strip, or else the next two that do. The newest always stays as it is.
    /// </summary>
    private IReadOnlyList<VisitPhoto> JoinInAStrip()
    {
        if (strip is null || _waiting.Count <= MostApart) return [];

        for (var first = 0; first < _waiting.Count - MostApart; first++)
        {
            VisitPhoto[] earlier = [.. ListEarlier(first).Where(photo => !IsInAnother(photo, first))];
            if (strip.Pick(earlier) is { } kept) return Join(first, earlier, kept);
        }

        return [];
    }

    /// <summary>The two oldest become one, with a few of the earlier photos of both.</summary>
    private IReadOnlyList<VisitPhoto> JoinTheOldest()
    {
        var earlier = ListEarlier(0);
        return Join(0, earlier, EvenPick.ByTime(earlier, PacketMaker.Places));
    }

    /// <summary>The photos of this packet and the next before the newest one, each of them once.</summary>
    private VisitPhoto[] ListEarlier(int first) =>
    [
        .. _waiting[first].Earlier.OfType<VisitPhoto>().Append(_waiting[first].Current)
            .Concat(_waiting[first + 1].Earlier.OfType<VisitPhoto>()).DistinctBy(photo => photo.Number)
    ];

    /// <summary>Whether the photo closes another packet than this one.</summary>
    private bool IsInAnother(VisitPhoto photo, int packet) =>
        photo.Number != _waiting[packet].Current.Number && _closing.Contains(photo.Number);

    /// <summary>Makes one packet of this and the next, and gives the photos that aren't kept.</summary>
    private IReadOnlyList<VisitPhoto> Join(int first, IReadOnlyList<VisitPhoto> earlier,
        IReadOnlyList<VisitPhoto> kept)
    {
        _closing.Remove(_waiting[first].Current.Number);
        _waiting[first + 1] = _waiting[first + 1] with { Earlier = kept };
        _waiting.RemoveAt(first);
        return [.. earlier.Except(kept)];
    }
}

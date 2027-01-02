using Nagwag.Packs.Watch.Photos;

namespace Nagwag.Packs.Watch.Movements.Waking.Taking.Packets.Streamed;

/// <summary>
/// Makes packets of three seconds of the photos as they come, by the time the Eye took them. It holds one unfinished
/// packet and nothing else.
/// </summary>
internal sealed class PacketMaker
{
    /// <summary>How many half seconds a packet has before its closing photo.</summary>
    public const int Places = 6;

    private static readonly TimeSpan Place = TimeSpan.FromMilliseconds(500);

    /// <summary>
    /// How long after the photo before it one may be taken and still belong to the same packet. After a longer hole
    /// the two tell nothing of each other.
    /// </summary>
    private static readonly TimeSpan LongestHole = Places * Place;

    private VisitPhoto?[] _earlier = new VisitPhoto?[Places];

    /// <summary>The newest photo, and where it stands; none before the first.</summary>
    private VisitPhoto? _last;

    private int _lastPlace;
    private DateTimeOffset _began;
    private int _photos;
    private int _packets;

    /// <summary>
    /// Takes the next photo, and gives the packet it closes, if any. That photo begins the next one too, so what
    /// happens between two packets is in one of them.
    /// </summary>
    public VisitPacket? Take(EyePhoto photo, DateTimeOffset takenAt)
    {
        var still = new VisitPhoto(++_photos, takenAt, photo);
        if (_last is not { } last)
        {
            Begin(still);
            return null;
        }

        // The Eye's clock was set, or nothing came for a while, so what there was is a packet of its own.
        if (takenAt <= last.At || takenAt - last.At > LongestHole)
        {
            var cut = Close(isFinal: false);
            Begin(still);
            return cut;
        }

        // Each has a place of its own. A place that stays empty is a photo that never came, never an empty room.
        var place = Math.Max((int)Math.Round((takenAt - _began) / Place), _lastPlace + 1);
        if (place < Places)
        {
            (_earlier[place], _last, _lastPlace) = (still, still, place);
            return null;
        }

        var packet = new VisitPacket(++_packets, Array.AsReadOnly(_earlier), still);
        Begin(still);
        return packet;
    }

    /// <summary>
    /// The photos no packet has had yet, as the last packet before the photos stop; none when there are none.
    /// </summary>
    public VisitPacket? Finish()
    {
        var last = Close(isFinal: true);
        _last = null;
        return last;
    }

    /// <summary>The unfinished packet closed by its newest photo; none with nothing but its first.</summary>
    private VisitPacket? Close(bool isFinal)
    {
        if (_last is not { } last || _lastPlace == 0) return null;

        _earlier[_lastPlace] = null;
        return new VisitPacket(++_packets, Array.AsReadOnly(_earlier), last) { IsFinalCheck = isFinal };
    }

    /// <summary>A packet begins with this photo.</summary>
    private void Begin(VisitPhoto still)
    {
        _earlier = new VisitPhoto?[Places];
        (_earlier[0], _last, _lastPlace, _began) = (still, still, 0, still.At);
    }
}

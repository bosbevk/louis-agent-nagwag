using Nagwag.Packs.Watch.Movements.Waking.Taking;
using Nagwag.Packs.Watch.Movements.Waking.Taking.Packets;
using Nagwag.Packs.Watch.Movements.Waking.Taking.Packets.Streamed;
using Nagwag.Packs.Watch.Photos;
using Nagwag.Packs.Watch.Tests.Photos.Asking;

namespace Nagwag.Packs.Watch.Tests.Movements.Waking.Taking.Packets.Streamed;

/// <summary>
/// Packets that wait for a slow model become one strip of six photos. Whoever the person finder has on a photo stays in
/// a strip.
/// </summary>
[FixtureLifeCycle(LifeCycle.InstancePerTestCase)]
public sealed class JoinedPacketsTests
{
    private const int Strip = 6;

    private static readonly DateTimeOffset Began = new(2027, 1, 10, 18, 0, 0, TimeSpan.Zero);

    private readonly PacketMaker _maker = new();

    /// <summary>The numbers of the photos that may show somebody.</summary>
    private readonly HashSet<int> _somebody = [];

    /// <summary>With nobody on them, however many came, two wait: one of all that is old, and the newest.</summary>
    [Test]
    public void WithNobodyOnThem_NoMoreThanTwoWait()
    {
        var waiting = Joining();
        Put(waiting, photos: 31);
        var packets = TakeAll(waiting);

        Assert.That(packets.Select(packet => packet.Current.Number), Is.EqualTo(new[] { 31, 25 }));
        Assert.That(PhotosOf(packets[1]), Has.Count.EqualTo(Strip));
    }

    /// <summary>Two that wait are read as they are.</summary>
    [Test]
    public void TwoThatWait_StayApart()
    {
        var waiting = Joining();
        Put(waiting, photos: 13);

        Assert.That(TakeAll(waiting).Select(packet => packet.Number), Is.EqualTo(new[] { 2, 1 }));
    }

    /// <summary>The photos with somebody go along, and the places that are left show the time around them.</summary>
    [Test]
    public void PhotosWithSomebody_GoBeforeTheOthers()
    {
        _somebody.UnionWith([3, 4, 5, 9]);
        var waiting = Joining();
        var leftOut = Put(waiting, photos: 19);
        var joined = PhotosOf(TakeAll(waiting)[1]);

        Assert.Multiple(() =>
        {
            Assert.That(joined, Is.SupersetOf(_somebody).And.Ordered.And.Count.EqualTo(Strip));
            Assert.That(joined[^1], Is.EqualTo(13));
            Assert.That(leftOut.Intersect(joined.Concat(_somebody)), Is.Empty);
        });
    }

    /// <summary>
    /// Two with more of them than a strip has room for stay two, and the next two are joined where they can be.
    /// </summary>
    [Test]
    public void WithTooManyForOneStrip_TheyStayApart()
    {
        _somebody.UnionWith([2, 3, 4, 5, 8, 9]);
        var waiting = Joining();
        Put(waiting, photos: 25);

        Assert.That(TakeAll(waiting).Select(packet => packet.Current.Number), Is.EqualTo(new[] { 25, 19, 7 }));
    }

    /// <summary>Whatever comes and however slow the model is, each photo with somebody is in a strip.</summary>
    [Test]
    public void EachPhotoWithSomebody_IsInAStrip([Range(1, 20)] int seed)
    {
        var chance = new Random(seed);
        _somebody.UnionWith(Enumerable.Range(2, 89).Where(_ => chance.Next(100) < seed * 5));
        var (waiting, strips) = (Joining(), new List<VisitPacket>());
        for (var photo = 0; photo < 91; photo++)
        {
            Put(waiting, photos: 1, from: photo);
            if (chance.Next(10) == 0 && waiting.TakeNow() is { } read) strips.Add(read);
        }

        strips.AddRange(TakeAll(waiting));
        // A strip has room for the newest six of a packet.
        Assert.That(strips.SelectMany(packet => PhotosOf(packet).TakeLast(Strip)), Is.SupersetOf(_somebody));
    }

    private WaitingPackets Joining() => new(new StripRoom(Strip, photo => _somebody.Contains(photo.Number)));

    /// <summary>So many photos come, half a second apart. Gives the numbers of those that were left out.</summary>
    private List<int> Put(WaitingPackets waiting, int photos, int from = 0) =>
    [
        .. Enumerable.Range(from, photos)
            .Select(slot => _maker.Take(new EyePhoto(StagedCamera.Picture, ""), Began.AddSeconds(slot * 0.5)))
            .OfType<VisitPacket>().SelectMany(waiting.Put).Select(photo => photo.Number)
    ];

    /// <summary>Those that wait, in the order they are handed out.</summary>
    private static List<VisitPacket> TakeAll(WaitingPackets waiting)
    {
        var packets = new List<VisitPacket>();
        while (waiting.TakeNow() is { } packet) packets.Add(packet);
        return packets;
    }

    /// <summary>The numbers of a packet's photos, the closing one as the last.</summary>
    private static List<int> PhotosOf(VisitPacket packet) =>
        [.. packet.Earlier.OfType<VisitPhoto>().Append(packet.Current).Select(photo => photo.Number)];
}

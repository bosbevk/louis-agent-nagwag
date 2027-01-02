using Nagwag.Packs.Watch.Movements.Waking.Taking.Packets;
using Nagwag.Packs.Watch.Movements.Waking.Taking.Packets.Streamed;
using Nagwag.Packs.Watch.Photos;
using Nagwag.Packs.Watch.Tests.Photos.Asking;

namespace Nagwag.Packs.Watch.Tests.Movements.Waking.Taking.Packets.Streamed;

/// <summary>What becomes of photos that come every half second: packets of three seconds, and some may wait.</summary>
[FixtureLifeCycle(LifeCycle.InstancePerTestCase)]
public sealed class StreamedPacketsTests
{
    private static readonly DateTimeOffset Began = new(2027, 1, 10, 18, 0, 0, TimeSpan.Zero);

    private readonly PacketMaker _maker = new();
    private readonly WaitingPackets _waiting = new();

    /// <summary>Six photos and the one that closes them, which begins the next packet too.</summary>
    [Test]
    public void EveryThreeSeconds_APacketIsWhole()
    {
        var packets = Take(Enumerable.Range(0, 13).Select(slot => slot * 0.5));

        Assert.That(packets.Select(Tell), Is.EqualTo(new[] { "1: 1 2 3 4 5 6 | 7", "2: 7 8 9 10 11 12 | 13" }));
    }

    /// <summary>A photo that never came leaves its place empty, and two close together both have one.</summary>
    [Test]
    public void AMissingPhoto_LeavesItsPlaceEmpty()
    {
        var packets = Take([0, 0.1, 1.6, 3.0]);

        Assert.That(packets.Select(Tell), Is.EqualTo(new[] { "1: 1 2 - 3 - - | 4" }));
    }

    /// <summary>After a long hole, or an Eye's clock set back, the photos before are a packet of their own.</summary>
    [TestCase(9.0)]
    [TestCase(-60.0)]
    public void PhotosFarApart_NeverShareAPacket(double next)
    {
        var packets = Take([0, 0.5, 1, next, next + 0.5]);

        Assert.That(packets.Append(_maker.Finish()!).Select(Tell),
            Is.EqualTo(new[] { "1: 1 2 - - - - | 3", "2: 4 - - - - - | 5" }));
    }

    /// <summary>At the end what is left is the last packet, and a photo a packet had never goes alone.</summary>
    [Test]
    public void TheEnd_GivesWhatIsLeft_Once()
    {
        Take([0, 0.5, 1]);
        var last = _maker.Finish();
        var after = _maker.Finish();
        Take([5]);

        Assert.That((Tell(last!), last!.IsFinalCheck, after, _maker.Finish()),
            Is.EqualTo(("1: 1 2 - - - - | 3", true, default(VisitPacket), default(VisitPacket))));
    }

    /// <summary>
    /// However long the reader is busy, no more than a minute of packets waits, the newest of them first and whole.
    /// The two oldest become one each time, and every photo that is in none is counted.
    /// </summary>
    [Test]
    public void WhileTheReaderIsBusy_AMinuteOfPacketsWaits_AndNoPhotoIsLostUncounted()
    {
        var leftOut = Take(Enumerable.Range(0, 241).Select(slot => slot * 0.5))
            .Sum(packet => _waiting.Put(packet).Count);
        var packets = TakeAll();

        var photos = packets.SelectMany(one => one.Earlier.Append(one.Current)).Select(one => one!.Number).Distinct();
        Assert.Multiple(() =>
        {
            Assert.That(packets, Has.Count.EqualTo(WaitingPackets.Most));
            Assert.That(packets.Select(one => one.Number), Is.EqualTo(Enumerable.Range(21, 20).Reverse()));
            Assert.That(photos.Count() + leftOut, Is.EqualTo(241));
        });
    }

    /// <summary>
    /// The photos of the oldest packet are spread over all of its time, however often newer ones joined it. Six over a
    /// minute are twelve seconds apart, and none may be much further.
    /// </summary>
    [Test]
    public void APacketThatWaitedLong_HasNoLongHole()
    {
        foreach (var packet in Take(Enumerable.Range(0, 241).Select(slot => slot * 0.5))) _waiting.Put(packet);

        var seconds = TakeAll()[^1].Earlier.Select(one => (one!.At - Began).TotalSeconds).ToArray();
        var holes = seconds.Zip(seconds.Skip(1), (one, next) => next - one);
        Assert.That(seconds[0], Is.Zero);
        Assert.That(holes.Max(), Is.LessThanOrEqualTo(18), string.Join(' ', seconds));
    }

    /// <summary>A reader waits for the next packet, and hears that no more come once it has taken the last.</summary>
    [Test]
    public async Task AReader_WaitsForThePacket_AndForTheEnd()
    {
        var first = _waiting.HasOneAsync(CancellationToken.None);
        var waited = !first.IsCompleted;
        _waiting.Put(Take([0, 0.5, 3]).Single());
        var came = await first;
        _waiting.Complete();
        var isLeft = await _waiting.HasOneAsync(CancellationToken.None);
        TakeAll();

        Assert.That((waited, came, isLeft, await _waiting.HasOneAsync(CancellationToken.None)),
            Is.EqualTo((true, true, true, false)));
    }

    /// <summary>Those that wait, in the order they are handed out.</summary>
    private List<VisitPacket> TakeAll()
    {
        var packets = new List<VisitPacket>();
        while (_waiting.TakeNow() is { } packet) packets.Add(packet);
        return packets;
    }

    /// <summary>The packets that photos taken at these seconds make.</summary>
    private List<VisitPacket> Take(IEnumerable<double> seconds) =>
    [
        .. seconds.Select(at => _maker.Take(new EyePhoto(StagedCamera.Picture, ""), Began.AddSeconds(at)))
            .OfType<VisitPacket>()
    ];

    /// <summary>A packet's number, the numbers in its six places, and its closing photo.</summary>
    private static string Tell(VisitPacket packet) =>
        $"{packet.Number}: {string.Join(' ', packet.Earlier.Select(one => one?.Number.ToString() ?? "-"))} | " +
        $"{packet.Current.Number}";
}

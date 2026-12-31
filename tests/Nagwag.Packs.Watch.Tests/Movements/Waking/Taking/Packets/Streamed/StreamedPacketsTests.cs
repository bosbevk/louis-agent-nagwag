using Nagwag.Packs.Watch.Movements.Waking.Taking.Packets;
using Nagwag.Packs.Watch.Movements.Waking.Taking.Packets.Streamed;
using Nagwag.Packs.Watch.Photos;
using Nagwag.Packs.Watch.Tests.Photos.Asking;

namespace Nagwag.Packs.Watch.Tests.Movements.Waking.Taking.Packets.Streamed;

/// <summary>What becomes of photos that come every half second: packets of three seconds, and one may wait.</summary>
[FixtureLifeCycle(LifeCycle.InstancePerTestCase)]
public sealed class StreamedPacketsTests
{
    private static readonly DateTimeOffset Began = new(2027, 1, 10, 18, 0, 0, TimeSpan.Zero);

    private readonly PacketMaker _maker = new();
    private readonly WaitingPacket _waiting = new();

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
    /// However long the reader is busy, one packet waits. It has the newest photo and a few from all of the time, and
    /// every photo that is in none is counted.
    /// </summary>
    [Test]
    public async Task WhileTheReaderIsBusy_OnePacketWaits_AndNoPhotoIsLostUncounted()
    {
        var leftOut = Take(Enumerable.Range(0, 61).Select(slot => slot * 0.5)).Sum(_waiting.Put);

        var packet = await _waiting.TakeAsync(CancellationToken.None);
        Assert.Multiple(() =>
        {
            Assert.That(packet!.Current.Number, Is.EqualTo(61));
            Assert.That(packet.Earlier, Has.Count.EqualTo(6).And.All.Not.Null);
            Assert.That(packet.Earlier[^1]!.Number, Is.EqualTo(60));
            Assert.That(packet.Earlier.Count + 1 + leftOut, Is.EqualTo(61));
            Assert.That(_waiting.TakeNow(), Is.Null);
        });
    }

    /// <summary>A reader waits for the next packet, and hears when no more come.</summary>
    [Test]
    public async Task AReader_WaitsForThePacket_AndForTheEnd()
    {
        var first = _waiting.TakeAsync(CancellationToken.None);
        var waited = !first.IsCompleted;
        _waiting.Put(Take([0, 0.5, 3]).Single());
        _waiting.Put(Take([3.5, 6]).Single());
        var packet = await first;
        _waiting.Complete();
        _ = await _waiting.TakeAsync(CancellationToken.None);

        Assert.That((waited, packet is null, await _waiting.TakeAsync(CancellationToken.None)),
            Is.EqualTo((true, false, default(VisitPacket))));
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

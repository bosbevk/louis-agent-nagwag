using Microsoft.Extensions.AI;
using Nagwag.Packs.Watch.Movements.Recording;
using Nagwag.Packs.Watch.Movements.Waking;
using Nagwag.Packs.Watch.Movements.Waking.Following.Actions;
using Nagwag.Packs.Watch.Movements.Waking.Taking;
using Nagwag.Packs.Watch.Movements.Waking.Taking.Packets;
using Nagwag.Packs.Watch.Photos;
using Nagwag.Packs.Watch.Reading;
using Nagwag.Packs.Watch.Reading.Doing;
using Nagwag.Packs.Watch.Reading.Doing.Asking;
using Nagwag.Packs.Watch.Tests.Reading.Fakes;
using Nagwag.Pictures.Opening;
using Nagwag.Testing;

namespace Nagwag.Packs.Watch.Tests.Movements.Waking.Following.Actions;

/// <summary>
/// A packet read by a model that takes few and small photos: a set number of them, one by one, spread evenly and always
/// with the newest, each no longer than its profile says.
/// </summary>
public sealed class OneByOneTests
{
    private const string Answer = """{"steps":[],"now":"opens the gate","seen":"clear"}""";

    private static readonly byte[] Still =
        File.ReadAllBytes(RepositoryFolder.PathOf("src/Nagwag.Devices.Emulators/Camera/Pictures/night-001.jpg"));

    private static readonly WakeLimits Limits = WakeLimits.Default with { ReadVisitActions = true };

    /// <summary>The packet's six earlier stills are numbered 1 to 6 and the newest is 7.</summary>
    [TestCase(1, new long[] { 7 })]
    [TestCase(2, new long[] { 1, 7 })]
    [TestCase(3, new long[] { 1, 4, 7 })]
    [TestCase(4, new long[] { 1, 3, 5, 7 })]
    [TestCase(6, new long[] { 1, 2, 3, 4, 5, 7 })]
    public async Task APacketsPhotos_AreSpreadEvenly_WithTheNewestLast(int most, long[] sent)
    {
        await using var visit = new FollowRig();

        var question = Ask(visit, most, Packet())!;

        Assert.Multiple(() =>
        {
            Assert.That(question.Way, Is.EqualTo(DoingWay.Separate));
            Assert.That(question.Photos.Select(photo => photo.Number), Is.EqualTo(sent));
            Assert.That(question.HasItsPictures, Is.True);
        });
    }

    /// <summary>
    /// A slot with no still, or one that can't be opened, is passed over. With fewer than two left beside the newest
    /// nothing is asked, unless only one or two photos were wanted anyway.
    /// </summary>
    [TestCase(6, new[] { 2, 5 }, new long[] { 2, 5, 7 })]
    [TestCase(6, new[] { 2 }, null)]
    [TestCase(2, new[] { 2 }, new long[] { 2, 7 })]
    [TestCase(1, new[] { 2 }, new long[] { 7 })]
    public async Task MissingStills_ArePassedOver(int most, int[] there, long[]? sent)
    {
        await using var visit = new FollowRig();

        var question = Ask(visit, most, Packet(there));

        Assert.That(question?.Photos.Select(photo => photo.Number), Is.EqualTo(sent));
    }

    /// <summary>
    /// Every picture of the request is a small copy, the answer has the room its profile gives, and the photo kept is
    /// the one that was taken. The test recorder gets the photos and no collage.
    /// </summary>
    [Test]
    public async Task ThePhotos_GoOutSmall_AndStayWhole()
    {
        var exported = new List<WatchPhotoRead>();
        await using var visit = new FollowRig(lookSide: 640, recordTestRead: exported.Add);
        visit.Show(Answer);
        var limits = Limits with { PacketPhotos = 3, PacketAnswerTokens = 120 };
        var packet = Packet();

        var read = await ReadAsync(visit, limits, packet);

        var ask = visit.Reader.Asks.Single();
        var evidence = exported.Single();
        Assert.Multiple(() =>
        {
            Assert.That(read!.Now, Is.EqualTo("opens the gate"));
            Assert.That(SidesOf(ask), Is.EqualTo(new[] { 640, 640, 640 }));
            Assert.That(ask.Options!.MaxOutputTokens, Is.EqualTo(120));
            Assert.That(packet.Current.Photo.Jpeg.ToArray(), Is.EqualTo(Still));
            Assert.That(evidence.Action!.Collage, Is.Null);
            Assert.That(evidence.Action.Prior.Select(frame => frame.TileNumber), Is.EqualTo(new long[] { 1, 4 }));
        });
    }

    /// <summary>With no number of photos set, the size holds for the collage and the newest photo beside it.</summary>
    [TestCase(null, new[] { 1344, 1280 })]
    [TestCase(640, new[] { 640, 640 })]
    public async Task TheCollageWay_KeepsToTheSizeToo(int? side, int[] sides)
    {
        await using var visit = new FollowRig(lookSide: side);
        visit.Show(Answer);

        await ReadAsync(visit, Limits, Packet());

        Assert.That(SidesOf(visit.Reader.Asks.Single()), Is.EqualTo(sides));
        Assert.That(visit.Reader.Asks.Single().Options!.MaxOutputTokens, Is.EqualTo(300));
    }

    /// <summary>
    /// The earlier photos may be smaller still, since they only show how somebody moved. The newest keeps the size of a
    /// look, and with no size for the earlier ones all are as large as it.
    /// </summary>
    [TestCase(800, 576, new[] { 576, 576, 800 })]
    [TestCase(800, null, new[] { 800, 800, 800 })]
    [TestCase(null, 576, new[] { 576, 576, 1280 })]
    [TestCase(null, null, new[] { 1280, 1280, 1280 })]
    public async Task TheEarlierPhotos_HaveASizeOfTheirOwn(int? look, int? earlier, int[] sides)
    {
        await using var visit = new FollowRig();
        var question = Ask(visit, most: 3, Packet())!;

        var small = ReaderWith(look, earlier).MakeSmaller(question);

        Assert.That(small.Small.Select(LongestOf), Is.EqualTo(sides));
        Assert.That(small.Photos, Is.EqualTo(question.Photos));
    }

    /// <summary>A collage is no earlier photo, so that size leaves it and the newest photo beside it alone.</summary>
    [Test]
    public async Task TheCollage_TakesNothingOfTheEarlierPhotosSize()
    {
        await using var visit = new FollowRig();
        var question = ActionOf(visit, Limits).MakeQuestion(Packet())!;

        var small = ReaderWith(look: 800, earlier: 576).MakeSmaller(question);

        Assert.That((question.Way, LongestOf(small.Small.Single()), LongestOf(small.Newest!)),
            Is.EqualTo((DoingWay.Collage, 800, 800)));
    }

    /// <summary>A packet that first waits for a model on this computer has twice the time.</summary>
    [TestCase(false, 15)]
    [TestCase(true, 30)]
    public async Task APacketThatWaitsItsTurn_HasMoreTime(bool readsAll, int seconds)
    {
        await using var visit = new FollowRig();

        var longest = ActionOf(visit, Limits with { ReadsEveryPacket = readsAll }).LongestReadBy(visit.Story);

        Assert.That(longest, Is.EqualTo(TimeSpan.FromSeconds(seconds)));
    }

    /// <summary>A reader with these two sizes. Its model is asked nothing here.</summary>
    private static PictureReader ReaderWith(int? look, int? earlier)
    {
        var limits = ReadingLimits.Default with { LookSide = look, EarlierSide = earlier };
        return new PictureReader(PretendModel.Silent(), limits, TimeProvider.System);
    }

    private static int LongestOf(PictureToRead picture)
    {
        var size = PictureSize.TryRead(picture.Jpeg.Span)!;
        return Math.Max(size.Width, size.Height);
    }

    /// <summary>What is asked about this packet when so many photos may go.</summary>
    private static DoingQuestion? Ask(FollowRig visit, int most, VisitPacket packet) =>
        ActionOf(visit, Limits with { PacketPhotos = most }).MakeQuestion(packet);

    /// <summary>What the pretend model says of this packet.</summary>
    private static Task<DoingReading?> ReadAsync(FollowRig visit, WakeLimits limits, VisitPacket packet)
    {
        var action = ActionOf(visit, limits);
        return action.ReadPacketAsync(visit.Story, packet, action.MakeQuestion(packet)!, CancellationToken.None);
    }

    /// <summary>The reading of actions within these limits. It asks nothing of the other parts here.</summary>
    private static VisitAction ActionOf(FollowRig visit, WakeLimits limits) =>
        new(visit.Rig.Parts, limits, DoingLimits.Watch, visit.Rig.Clock);

    /// <summary>A packet with these of its six earlier stills, all of them when none is named.</summary>
    private static VisitPacket Packet(params int[] there)
    {
        var at = new DateTimeOffset(2027, 1, 10, 20, 0, 0, TimeSpan.Zero);
        VisitPhoto Photo(int number) =>
            new(number, at.AddSeconds(number / 2.0), new EyePhoto(Still, $"Capture {number}"));

        return new VisitPacket(1, [.. Enumerable.Range(1, 6).Select(number =>
            there.Length == 0 || there.Contains(number) ? Photo(number) : null)], Photo(7));
    }

    /// <summary>The longest side of each picture of a request.</summary>
    private static int[] SidesOf(KeptAsk ask) =>
    [
        .. ask.Messages.SelectMany(message => message.Contents).OfType<DataContent>()
            .Select(photo => PictureSize.TryRead(photo.Data.Span)!).Select(size => Math.Max(size.Width, size.Height))
    ];
}

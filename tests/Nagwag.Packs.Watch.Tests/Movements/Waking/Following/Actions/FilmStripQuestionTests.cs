using Microsoft.Extensions.AI;
using Nagwag.Packs.Watch.Movements.Recording;
using Nagwag.Packs.Watch.Movements.Waking;
using Nagwag.Packs.Watch.Movements.Waking.Following.Actions;
using Nagwag.Packs.Watch.Movements.Waking.Following.Judging;
using Nagwag.Packs.Watch.Movements.Waking.Taking;
using Nagwag.Packs.Watch.Movements.Waking.Taking.Packets;
using Nagwag.Packs.Watch.Photos;
using Nagwag.Packs.Watch.Reading.Doing;
using Nagwag.Packs.Watch.Reading.Failures;
using Nagwag.Packs.Watch.Reading.Doing.Asking;
using Nagwag.Packs.Watch.Spotting;
using Nagwag.Packs.Watch.Spotting.Pretend;
using Nagwag.Packs.Watch.Spotting.Stills;
using Nagwag.Packs.Watch.Spotting.Tracks;
using Nagwag.Packs.Watch.Tests.Movements.Waking.Following.Judging;
using Nagwag.Pictures.Opening;
using Nagwag.Testing;

namespace Nagwag.Packs.Watch.Tests.Movements.Waking.Following.Actions;

/// <summary>A packet that goes to the model as one film strip.</summary>
public sealed class FilmStripQuestionTests
{
    /// <summary>What the person finder makes of the packet's photos.</summary>
    public enum Finder
    {
        FindsSomebody,
        FindsNobody,
        TakesTooLong,
        Fails,
        IsNotThere
    }

    private static readonly byte[] Still =
        File.ReadAllBytes(RepositoryFolder.PathOf("src/Nagwag.Devices.Emulators/Camera/Pictures/night-001.jpg"));

    private static readonly byte[] Cut = Still[..2000];

    private static readonly WakeLimits Limits = WakeLimits.Default with
    {
        ReadVisitActions = true,
        PacketPhotos = 6,
        PacketWay = DoingWay.FilmStrip
    };

    /// <summary>
    /// Whatever the person finder makes of the photos, and without one too, the model gets one strip. It is as large as
    /// it was drawn although a look's pictures are smaller, and the log says why no close-up went with it.
    /// </summary>
    [TestCase(Finder.FindsSomebody, "one strip, 2 rows of 3")]
    [TestCase(Finder.FindsNobody, "one strip, no close-up (the person finder saw nobody), 2 rows of 3")]
    [TestCase(Finder.TakesTooLong, "one strip, no close-up (no close-up came in time), 2 rows of 3")]
    [TestCase(Finder.Fails, "one strip, no close-up (the person finder failed), 2 rows of 3")]
    [TestCase(Finder.IsNotThere, "one strip, no close-up (there is no person finder), 2 rows of 3")]
    public async Task APacket_IsAlwaysOneStrip(Finder finder, string logged)
    {
        StillBook? book = null;
        await using var visit = new FollowRig(lookSide: 640, judge: finder is Finder.IsNotThere ? null : rig =>
        {
            var spotter = new PretendSpotter(rig.Clock)
            {
                Boxes = finder is Finder.FindsNobody ? [] : [JudgeRig.Person],
                TakesToLook = finder is Finder.TakesTooLong ? TimeSpan.FromMinutes(5) : TimeSpan.Zero,
                Failure = finder is Finder.Fails ? new InvalidOperationException("It broke.") : null
            };
            book = new StillBook(spotter, new LocalTracker(new TrackLimits(), rig.Clock));
            return new PhotoJudge(book, SpotLimits.Default, new AwakeLog(rig.Log), rig.Clock);
        });
        visit.Show("""
            {"steps":[{"who":"only","kind":"opens","from":2,"to":6,"what":"the gate"}],"now":"","seen":"clear"}
            """);
        var action = ActionOf(visit, Limits);
        var packet = Packet([1, 2, 3, 4, 5, 6]);

        // In a visit each still was looked at as it came in, unless the finder is behind.
        if (book is not null && finder is not Finder.TakesTooLong)
            foreach (var one in packet.Earlier.OfType<VisitPhoto>()) await book.LookAsync(one.Photo, default);
        // Time passes here only for a finder that is late, so with the others the strip waits for nothing.
        var reading = action.ReadPacketAsync(visit.Story, packet, action.MakeQuestion(packet)!,
            CancellationToken.None);
        if (finder is Finder.TakesTooLong)
        {
            await visit.Rig.UntilAsync(() => visit.Rig.Clock.Runs(SpotLimits.PacketWaits), "The wait for the finder");
            visit.Rig.Clock.Advance(SpotLimits.PacketWaits);
        }

        var read = await reading;

        var sent = visit.Reader.Asks.Single().Messages.SelectMany(message => message.Contents).OfType<DataContent>();
        var sizes = sent.Select(one => PictureSize.TryRead(one.Data.Span)!).Select(size => size.Width).ToArray();
        // The close-ups come last, and how many there are is the finder's own matter.
        Assert.That(sizes[0], Is.EqualTo(2014));
        Assert.That(sizes.Length > 1, Is.EqualTo(finder is Finder.FindsSomebody));
        Assert.That(read!.Steps.Single().What, Is.EqualTo("the gate"));
        Assert.That(ListSets(visit), Is.EqualTo(new[]
        {
            $"The set of photos up to 2027-01-10T20:00:03.000Z went to the Looking agent as {logged}. " +
            "It was read in 0 ms."
        }));
    }

    /// <summary>
    /// A finder that is done with the newest photo and not yet with the others gets what is left of half a second for
    /// all of those together. Then the strip goes, with the close-up there is.
    /// </summary>
    [Test]
    public async Task TheStrip_WaitsHalfASecondInAll()
    {
        var takes = TimeSpan.FromSeconds(0.3);
        await using var visit = new FollowRig(judge: rig => new PhotoJudge(
            new StillBook(new PretendSpotter(rig.Clock)
            {
                Boxes = [JudgeRig.Person],
                TakesToLook = takes
            }, new LocalTracker(new TrackLimits(), rig.Clock)), SpotLimits.Default, new AwakeLog(rig.Log), rig.Clock));
        var (action, clock) = (ActionOf(visit, Limits), visit.Rig.Clock);
        var packet = Packet([1, 2, 3, 4, 5, 6]);

        var reading = action.ReadPacketAsync(visit.Story, packet, action.MakeQuestion(packet)!,
            CancellationToken.None);
        await visit.Rig.UntilAsync(() => clock.Runs(SpotLimits.PacketWaits) && clock.Runs(takes), "The newest photo");
        clock.Advance(takes);
        var left = SpotLimits.PacketWaits - takes;
        await visit.Rig.UntilAsync(() => clock.Runs(left) && clock.Runs(takes), "What is left for the others");
        clock.Advance(left);
        await visit.Rig.UntilAsync(() => visit.Reader.Asks.Count == 1, "The question");
        await ((Task)reading).ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);

        Assert.That(ListSets(visit).Single(), Does.Contain("as one strip, 2 rows of 3."));
    }

    /// <summary>A reading that fails is in the log too, with the time it took and how the photos went.</summary>
    [Test]
    public async Task APacketThatCannotBeRead_IsInTheLog()
    {
        await using var visit = new FollowRig();
        var answer = new TaskCompletionSource<string>();
        visit.ShowInTurn(() => answer.Task);
        var action = ActionOf(visit, Limits);
        var packet = Packet([1, 2, 3, 4, 5, 6]);

        var reading = action.ReadPacketAsync(visit.Story, packet, action.MakeQuestion(packet)!,
            CancellationToken.None);
        await visit.Rig.UntilAsync(() => visit.Reader.Asks.Count == 1, "The question");
        visit.Rig.Clock.Advance(TimeSpan.FromSeconds(2));
        answer.SetResult("no form at all");

        Assert.That(async () => await reading, Throws.TypeOf<ReadingFailedException>());
        Assert.That(ListSets(visit).Single(), Does.EndWith("It gave no answer in 2000 ms."));
    }

    /// <summary>
    /// Of a whole packet the newest six go, which are truly half a second apart. A step of the answer still points to
    /// the photos it names.
    /// </summary>
    [Test]
    public async Task AWholePacket_LeavesItsOldestPhotoOut()
    {
        var exported = new List<WatchPhotoRead>();
        await using var visit = new FollowRig(recordTestRead: exported.Add);
        visit.Show("""
            {"steps":[{"who":"only","kind":"opens","from":44,"to":49,"what":"the gate"}],"now":"","seen":"clear"}
            """);
        var action = ActionOf(visit, Limits);
        var packet = Packet([43, 44, 45, 46, 47, 48, 49]);

        var strip = action.MakeQuestion(packet)!;
        var read = await action.ReadPacketAsync(visit.Story, packet, strip, CancellationToken.None);

        var newest = new long[] { 44, 45, 46, 47, 48, 49 };
        Assert.That(strip.Photos.Select(photo => photo.Number), Is.EqualTo(newest));
        Assert.That(strip.IsEveryHalfSecond, Is.True);
        Assert.That(read!.Steps.Select(step => (step.From, step.To)), Is.EqualTo(new[] { (44L, 49L) }));
        Assert.That(exported.Single().Action!.Prior.Select(frame => frame.TileNumber), Is.EqualTo(newest[..^1]));
    }

    /// <summary>
    /// A lost photo leaves the others their own numbers and times, in the place's zone, and they are then not told as
    /// half a second apart.
    /// </summary>
    [TestCase(new[] { 1, 2, 3, 4, 5, 6 }, true)]
    [TestCase(new[] { 1, 2, 4, 5, 6 }, false)]
    public async Task ThePhotos_KeepTheirNumbersAndTimes(int[] there, bool isEven)
    {
        await using var visit = new FollowRig();

        var question = ActionOf(visit, Limits).MakeQuestion(Packet(there))!;

        Assert.That(question.Way, Is.EqualTo(DoingWay.FilmStrip));
        Assert.That(question.HasItsPictures, Is.True);
        Assert.That(question.Photos.Select(photo => photo.Number), Is.EqualTo(there));
        Assert.That(question.IsEveryHalfSecond, Is.EqualTo(isEven));

        var zone = TimeZoneInfo.CreateCustomTimeZone("farm", TimeSpan.FromHours(2), "farm", "farm");
        var strip = FilmStripQuestion.Of([.. Packet(there).Earlier.OfType<VisitPhoto>()], zone)!;
        Assert.That(strip.Photos[0].Time, Is.EqualTo("Sunday 10 January 2027   22:00:00.5"));
    }

    /// <summary>
    /// A photo that breaks off is left out of the strip. When it is the newest, or too few are left, the photos go one
    /// by one, so the model still gets them.
    /// </summary>
    [TestCase(2, DoingWay.FilmStrip)]
    [TestCase(6, DoingWay.Separate)]
    public async Task ABrokenPhoto_NeverCostsTheQuestion(int broken, DoingWay way)
    {
        await using var visit = new FollowRig();

        var question = ActionOf(visit, Limits).MakeQuestion(Packet([1, 2, 3, 4, 5, 6], broken))!;

        Assert.That(question.Way, Is.EqualTo(way));
        Assert.That(question.Photos, Has.Count.EqualTo(way is DoingWay.Separate ? 6 : 5));
    }

    /// <summary>With no way set, the number of photos picks it, as for the models that get no strip.</summary>
    [TestCase(null, null, DoingWay.Collage)]
    [TestCase(6, null, DoingWay.Separate)]
    [TestCase(null, DoingWay.FilmStrip, DoingWay.FilmStrip)]
    [TestCase(6, DoingWay.Collage, DoingWay.Collage)]
    public async Task TheWay_IsTheOneSet(int? most, DoingWay? set, DoingWay way)
    {
        await using var visit = new FollowRig();
        var limits = Limits with
        {
            PacketPhotos = most,
            PacketWay = set
        };

        Assert.That(ActionOf(visit, limits).MakeQuestion(Packet([1, 2, 3, 4, 5, 6]))!.Way, Is.EqualTo(way));
    }

    private static string[] ListSets(FollowRig visit) =>
    [
        .. visit.Rig.Log.Lines.Select(line => line.Text)
            .Where(text => text.StartsWith("The set of photos", StringComparison.Ordinal))
    ];

    /// <summary>The reading of actions within these limits. It asks nothing of the other parts here.</summary>
    private static VisitAction ActionOf(FollowRig visit, WakeLimits limits) =>
        new(visit.Rig.Parts, limits, DoingLimits.Watch, visit.Rig.Clock);

    /// <summary>A packet of photos half a second apart, the last of these numbers its newest.</summary>
    private static VisitPacket Packet(int[] there, int? broken = null)
    {
        var at = new DateTimeOffset(2027, 1, 10, 20, 0, 0, TimeSpan.Zero);
        var photos = there.Select(number => new VisitPhoto(number, at.AddSeconds(number / 2.0),
            new EyePhoto(number == broken ? Cut : Still, $"Capture {number}"))).ToArray();
        return new VisitPacket(1, photos[..^1], photos[^1]);
    }
}

using Microsoft.Extensions.AI;
using Microsoft.Extensions.Logging.Abstractions;
using Nagwag.Packs.Watch.Health;
using Nagwag.Packs.Watch.Movements.Keeping;
using Nagwag.Packs.Watch.Movements.Recording;
using Nagwag.Packs.Watch.Movements.Waking;
using Nagwag.Packs.Watch.Movements.Waking.Taking.Packets.Presence;
using Nagwag.Packs.Watch.Photos;
using Nagwag.Packs.Watch.Photos.Describing;
using Nagwag.Packs.Watch.Photos.Showing;
using Nagwag.Packs.Watch.Reading;
using Nagwag.Packs.Watch.Reading.Failures;
using Nagwag.Packs.Watch.Spotting;
using Nagwag.Packs.Watch.Spotting.Pretend;
using Nagwag.Packs.Watch.Spotting.Verdicts;
using Nagwag.Packs.Watch.Telling.Sources;
using Nagwag.Packs.Watch.Tests.Movements.Waking;
using Nagwag.Packs.Watch.Tests.Reading.Fakes;

namespace Nagwag.Packs.Watch.Tests;

/// <summary>What the pack makes of the model it is handed to read a photo with, before anybody asks for one.</summary>
public sealed class WatchPackTests
{
    /// <summary>
    /// A program that says there is a model and then hands none is wired wrong, and hears so as the tools are made.
    /// Otherwise a photo would be taken and shown first, and the AI would hear only that the model failed.
    /// </summary>
    [Test]
    public void AModelThatIsMissing_StopsTheToolsBeingMade() =>
        Assert.That(() => MakeViewTools(() => null!), Throws.ArgumentNullException);

    /// <summary>A program that hands no function at all still has the tool, which says it is switched off.</summary>
    [Test]
    public void WithNoModelAskedFor_TheToolsAreMade() =>
        Assert.That(MakeViewTools(readingModel: null), Has.Exactly(1).InstanceOf<ViewTools>());

    /// <summary>The watch has the detector a program hands over, and none where it hands none.</summary>
    [TestCase(true)]
    [TestCase(false)]
    public void OnlyADetectorHandedToThePack_ReachesTheWatch(bool isHanded)
    {
        var input = isHanded
            ? new DesktopPacketInput(3, TimeSpan.FromSeconds(1), (_, _) => Task.FromResult(VisitSubject.Uncertain))
            : null;
        var model = new PretendModel(_ => throw new InvalidOperationException("Nothing is read here."));
        var pack = new WatchPack(eye: null, PhotoLimits.Default, new NoScreen(), () => model, ReadingLimits.Default,
            EyeHealthLimits.Default, () => true, hasNoMotors: false, WakeLimits.Default, wakes: true)
        {
            PacketInput = input
        };
        var lines = new MovementLines(_ => { }, TimeProvider.System, (_, _) => { });

        var parts = pack.MakeParts(HealthRead.Unread(new TimeoutException()), NullLogger.Instance, host: null!, lines);

        Assert.That((parts.PacketInput, parts.Story is null), Is.EqualTo((input, false)));
    }

    /// <summary>
    /// With a finder in the program each photo goes by it first. With photos off nothing looks, the finder included.
    /// </summary>
    [TestCase(true)]
    [TestCase(false)]
    public async Task TheFinder_GetsAPhoto_OnlyWhereTheModelMay(bool mayRead)
    {
        var finder = new PretendSpotter(TimeProvider.System);
        var model = PretendModel.Saying("""{"seen":"clear","what":"a street","people":0,"persons":[],"others":[]}""");
        var pack = new WatchPack(eye: null, PhotoLimits.Default, new NoScreen(), mayRead ? () => model : null,
            ReadingLimits.Default, EyeHealthLimits.Default, () => true, hasNoMotors: false, WakeLimits.Default,
            wakes: true)
        {
            Spotter = new FittedSpotter(finder, SpotLimits.Default)
        };
        var lines = new MovementLines(_ => { }, TimeProvider.System, (_, _) => { });

        await using var host = new AwakeRig();
        var parts = pack.MakeParts(HealthRead.Unread(new TimeoutException()), NullLogger.Instance, host, lines);
        var photo = new EyePhoto(ReadingTry.Jpeg(1), "") { CaptureSequence = 5 };
        var read = parts.Story is { } story ? await story.ReadAsync(photo, () => { }, CancellationToken.None) : null;

        Assert.That(finder.Asked, Is.EqualTo(mayRead ? new[] { 5L } : []));
        Assert.That(read?.Verdict?.Verdict, Is.EqualTo(mayRead ? PersonVerdict.Nobody : (PersonVerdict?)null));
    }

    /// <summary>
    /// A photo is kept though its reading fails. The verdict on it goes to the test's record alone, since nothing was
    /// read that could stand beside the photo.
    /// </summary>
    [Test]
    public async Task AVerdictOnAFailedReading_IsNotKeptWithThePhoto()
    {
        var (keeper, recorded) = (new ListKeeper(), new List<WatchPhotoRead>());
        var model = PretendModel.Saying("not the form");
        var pack = new WatchPack(eye: null, PhotoLimits.Default, new NoScreen(), () => model, ReadingLimits.Default,
            EyeHealthLimits.Default, () => true, hasNoMotors: false, WakeLimits.Default, wakes: true)
        {
            Spotter = new FittedSpotter(new PretendSpotter(TimeProvider.System), SpotLimits.Default),
            PhotoKeeper = keeper,
            RecordTestRead = recorded.Add
        };
        var lines = new MovementLines(_ => { }, TimeProvider.System, (_, _) => { });
        await using var host = new AwakeRig();
        var parts = pack.MakeParts(HealthRead.Unread(new TimeoutException()), NullLogger.Instance, host, lines);
        var photo = new EyePhoto(ReadingTry.Jpeg(1), "") { CaptureSequence = 5 };

        Assert.ThrowsAsync<ReadingFailedException>(() =>
            parts.Story!.ReadAsync(photo, () => { }, CancellationToken.None));

        Assert.That(recorded.Single().Verdict, Is.Not.Null);
        Assert.That(keeper.Kept, Is.EqualTo(new[] { photo }));
        Assert.That(keeper.Reads, Is.Empty);
    }

    /// <summary>The tools of the pack's view set, with this for its model.</summary>
    private static IEnumerable<object> MakeViewTools(Func<IChatClient>? readingModel)
    {
        var pack = new WatchPack(eye: null, PhotoLimits.Default, new NoScreen(), readingModel, ReadingLimits.Default,
            EyeHealthLimits.Default, () => true, hasNoMotors: false, WakeLimits.Default);
        return [.. pack.Toolsets.Single(set => set.Name == WatchPack.View).CreateTools(null!)];
    }

    /// <summary>Lists what it is given to keep.</summary>
    private sealed class ListKeeper : IPhotoKeeper
    {
        /// <summary>The photos.</summary>
        public List<EyePhoto> Kept { get; } = [];

        /// <summary>What was read in them.</summary>
        public List<WatchPhotoRead> Reads { get; } = [];

        /// <inheritdoc />
        public void Keep(PhotoEvent during, EyePhoto photo) => Kept.Add(photo);

        /// <inheritdoc />
        public void NoteRead(WatchPhotoRead read) => Reads.Add(read);
    }

    /// <summary>A screen no test here ever shows a photo on.</summary>
    private sealed class NoScreen : IPhotoScreen
    {
        /// <inheritdoc />
        public string WhyNot() => "No photo is shown here.";

        /// <inheritdoc />
        public Task<string?> ShowAsync(EyePhoto photo, CancellationToken cancellationToken) =>
            throw new InvalidOperationException("No photo is taken here.");

        /// <inheritdoc />
        public void ShowPeopleUnknown() => throw new InvalidOperationException("No photo is read here.");
    }
}

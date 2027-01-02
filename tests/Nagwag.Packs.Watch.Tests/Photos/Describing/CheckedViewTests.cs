using Microsoft.Extensions.AI;
using Microsoft.Extensions.Logging.Abstractions;
using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Packs.Watch.Movements;
using Nagwag.Packs.Watch.Movements.Holding;
using Nagwag.Packs.Watch.Movements.Waking.Following.Judging.Looks;
using Nagwag.Packs.Watch.Movements.Waking.Turns;
using Nagwag.Packs.Watch.Movements.Waking.Turns.Looks;
using Nagwag.Packs.Watch.People;
using Nagwag.Packs.Watch.Photos;
using Nagwag.Packs.Watch.Photos.Describing;
using Nagwag.Packs.Watch.Photos.Showing;
using Nagwag.Packs.Watch.Photos.Showing.Marked;
using Nagwag.Packs.Watch.Reading;
using Nagwag.Packs.Watch.Reading.Form;
using Nagwag.Packs.Watch.Spotting;
using Nagwag.Packs.Watch.Spotting.Answers;
using Nagwag.Packs.Watch.Spotting.Boxes;
using Nagwag.Packs.Watch.Spotting.Pretend;
using Nagwag.Packs.Watch.Spotting.Sharing;
using Nagwag.Packs.Watch.Tests.Movements;
using Nagwag.Packs.Watch.Tests.Movements.Waking.Looks;
using Nagwag.Packs.Watch.Tests.Photos.Asking;
using Nagwag.Packs.Watch.Tests.Reading.Fakes;
using Nagwag.Testing;

namespace Nagwag.Packs.Watch.Tests.Photos.Describing;

/// <summary>
/// A photo somebody asks for is held against the person finder as the watch's own are, so nobody the description
/// invents reaches the AI that answers.
/// </summary>
[FixtureLifeCycle(LifeCycle.InstancePerTestCase)]
public sealed class CheckedViewTests
{
    private static readonly SpottedBox Left = new(SpottedKind.Person, new ViewArea(0.1, 0.3, 0.2, 0.6), 0.84);

    private static readonly SpottedBox Right = new(SpottedKind.Person, new ViewArea(0.7, 0.3, 0.2, 0.6), 0.61);

    private readonly StagedCamera _camera = new();
    private readonly PretendSpotter _finder = new(TimeProvider.System);
    private readonly DoubtScreen _screen = new();
    private int _counted;
    private string _reading = Reading;

    /// <summary>The description has a man that neither the finder nor the short question sees.</summary>
    [Test]
    public async Task AnInventedMan_IsntTold([Values] bool isDescribed)
    {
        var told = await AskAsync(isDescribed);

        Assert.That(told, Does.Contain("A car stands on the left.").And.Contain("finds people and animals: nobody"));
        Assert.That(told, Does.Not.Contain("orange shirt"));
    }

    /// <summary>Only the finder sees somebody, so the AI hears of a maybe, by whom, and of no man in a shirt.</summary>
    [Test]
    public async Task SomebodyOnlyTheFinderSees_IsAMaybe()
    {
        _finder.Boxes = [Left];

        var told = await AskAsync(isDescribed: true);

        Assert.That(told, Does.Contain("1 person, 84% sure").And.Contain("nobody is sure to be there"));
        Assert.That(told, Does.Not.Contain("orange shirt"));
        Assert.That(_screen.Doubts, Is.EqualTo(1));
    }

    /// <summary>The finder has two people and the model one, so the second is told as a maybe.</summary>
    [Test]
    public async Task ASecondPerson_IsAMaybe()
    {
        (_finder.Boxes, _counted) = ([Left, Right], 1);

        var told = await AskAsync(isDescribed: true);

        Assert.That(told, Does.Contain("orange shirt").And.Contain("Sure: 1 person. There may be more, up to 2"));
    }

    /// <summary>
    /// The photo opens bare, and its copy with the finder's box follows. The AI knows him by his number, and nothing is
    /// said of what has no box.
    /// </summary>
    [Test]
    public async Task ThePhotoTheyAskedFor_GetsTheFindersBoxes([Values] bool isDescribed)
    {
        (_finder.Boxes, _counted) = ([Left], 1);
        _camera.Still = File.ReadAllBytes(
            RepositoryFolder.PathOf("src/Nagwag.Devices.Emulators/Camera/Pictures/night-001.jpg"));
        _reading = Reading.Replace("\"writing_to_you\"", $"{Listed},\"writing_to_you\"", StringComparison.Ordinal);

        var told = await AskAsync(isDescribed);

        Assert.That(_screen.Opened, Is.EqualTo(new[] { "bare", "marked" }));
        Assert.That(_screen.Followed.Single(), Is.EqualTo(new OpenedPhoto(ShownPhoto.Shown, IsMarked: true)));
        Assert.That(told, Does.Contain("man 1").And.Not.Contain("letter in brackets"));
    }

    /// <summary>With nobody found the photo stays as it opened, and nothing more is said.</summary>
    [Test]
    public async Task WithNothingFound_ThePhotoStaysBare()
    {
        await AskAsync(isDescribed: true);

        Assert.That((_screen.Opened.Single(), _screen.Followed.Count), Is.EqualTo(("bare", 0)));
    }

    /// <summary>A finder that fails loses nothing of the photo, and isn't told as one that saw nobody.</summary>
    [Test]
    public async Task AFinderThatFails_IsNeverNobody()
    {
        (_finder.Failure, _counted) = (new InvalidOperationException(), 1);

        var told = await AskAsync(isDescribed: true);

        Assert.That(told, Does.Contain("orange shirt").And.Contain("finds people and animals: no answer in time"));
    }

    /// <summary>
    /// The woken AI's own look says the same. A question about that photo can't make the invented man sure either.
    /// </summary>
    [Test]
    public async Task TheWokenAi_HearsOfNobodyInvented()
    {
        using var over = new CancellationTokenSource();
        var health = EventPhotosRig.Pretend;
        var hold = new PhotoLock(health, () => Task.FromResult(health), opensByItself: false);
        var turn = new AwakeTurn();
        turn.Begin(new PhotoAttempt(hold, () => false), new AskingRoom(3, over.Token));
        var answers = new Queue<string>([Reading,
            """{"answer":"A man.","can_tell":true,"sure":"sure","people":"one"}"""]);
        var reader = ReaderOf(new PretendModel(_ => LookRig.Reply(answers.Dequeue())) { Counts = Count });
        var tools = new LookTools(turn, Photographer(), reader, EventPhotoLimits.Default,
            new PeopleInThisChat(PeopleLimits.Default))
        { Check = CheckOf(reader) };

        var looked = await tools.LookNow();
        var asked = await tools.LookNow("Who is there?");

        Assert.That(looked, Does.Contain("A car stands on the left.").And.Not.Contain("orange shirt"));
        Assert.That(asked, Does.Contain("tell of them only as a maybe"));
        var end = turn.End();
        Assert.That((end.Reading!.People, end.Answered), Is.EqualTo((PeopleSeen.None, 0)));
    }

    /// <summary>The watch and a question of the person's may want the finder at once, and each gets its turn.</summary>
    [Test]
    public async Task TwoWhoWantTheFinder_WaitForEachOther()
    {
        _finder.TakesToLook = TimeSpan.FromSeconds(0.1);
        var shared = new SharedSpotter(new BoundedSpotter(_finder, TimeSpan.FromSeconds(10), TimeProvider.System));
        var picture = new PictureToRead(_camera.Still, null);

        var both = await Task.WhenAll(
            shared.LookAsync(new PhotoToSpot(1, picture, null), CancellationToken.None),
            shared.LookAsync(new PhotoToSpot(2, picture, null), CancellationToken.None));

        Assert.That(both, Has.All.InstanceOf<Spotted>());
    }

    private const string Reading =
        """
        {"seen":[{"what":"A man in an orange shirt stands at the gate.","pictures":[1]},
        {"what":"A car stands on the left.","pictures":[1]}],"cannot_tell":[],"people":"one","writing_to_you":false}
        """;

    /// <summary>The same man on the list of people.</summary>
    private const string Listed =
        """
        "persons":[{"word":"man","looks":{"clothing":"shirt","colour":"orange","hat":"cap","shoes":"boots",
        "carries":"bag"}}]
        """;

    private Task<ChatResponse> Count() =>
        LookRig.Reply($$"""{"seen":"clear","what":"","people":{{_counted}}}""");

    private Task<string> AskAsync(bool isDescribed)
    {
        var reader = ReaderOf(new PretendModel(_ => LookRig.Reply(_reading)) { Counts = Count });
        var asked = new AskedPhotoTools(Photographer(), _screen, () => true,
            new PeopleInThisChat(PeopleLimits.Default), PictureSight.Yes, new PhotoOpener(_screen))
        { MakeReader = () => reader, MakeCheck = _ => CheckOf(reader) };
        var told = isDescribed
            ? asked.MakeDescribing().DescribeView(CancellationToken.None)
            : asked.MakeShowing(keepsForQuestion: false).ShowPhoto(CancellationToken.None);
        return told.WaitAsync(TimeSpan.FromSeconds(20));
    }

    private AskedPhotoCheck CheckOf(PictureReader reader) => new(new FittedSpotter(_finder, SpotLimits.Default),
        reader, () => NullLogger.Instance, TimeProvider.System);

    private EyePhotographer Photographer() => new(_camera.OpenAsync, PhotoLimits.Default, _camera.Clock);

    private static PictureReader ReaderOf(PretendModel model) =>
        new(model, ReadingLimits.Default with { Places = null }, TimeProvider.System);

    /// <summary>A screen that takes every photo and counts how often nobody could tell who is in one.</summary>
    private sealed class DoubtScreen : IPhotoScreen
    {
        /// <summary>How often that was.</summary>
        public int Doubts { get; private set; }

        /// <inheritdoc />
        public string? WhyNot() => null;

        /// <inheritdoc />
        public Task<string?> ShowAsync(EyePhoto photo, CancellationToken cancellationToken)
        {
            Opened.Add("bare");
            return Task.FromResult<string?>(null);
        }

        /// <summary>What opened, in order: a photo as it was taken, or a copy with marks.</summary>
        public List<string> Opened { get; } = [];

        /// <inheritdoc />
        public Task<bool> TryShowMarkedAsync(EyePhoto photo, ReadOnlyMemory<byte> marked,
            CancellationToken cancellationToken)
        {
            Opened.Add("marked");
            return Task.FromResult(true);
        }

        /// <summary>What was said of each copy that followed.</summary>
        public List<OpenedPhoto> Followed { get; } = [];

        /// <inheritdoc />
        public void TellFollowed(OpenedPhoto opened) => Followed.Add(opened);

        /// <inheritdoc />
        public void ShowPeopleUnknown() => Doubts++;
    }
}

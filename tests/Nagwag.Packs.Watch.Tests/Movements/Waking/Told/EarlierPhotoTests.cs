using Microsoft.Extensions.AI;
using Microsoft.Extensions.Time.Testing;
using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Packs.Watch.Movements.Keeping;
using Nagwag.Packs.Watch.Movements.Keeping.Finding;
using Nagwag.Packs.Watch.Movements.Keeping.Finding.Pictures;
using Nagwag.Packs.Watch.Movements.Recording;
using Nagwag.Packs.Watch.Movements.Waking.Told;
using Nagwag.Packs.Watch.Movements.Waking.Told.Asking;
using Nagwag.Packs.Watch.Photos;
using Nagwag.Packs.Watch.Photos.Losing;
using Nagwag.Packs.Watch.Reading;
using Nagwag.Packs.Watch.Reading.Story;
using Nagwag.Packs.Watch.Spotting.Boxes;
using Nagwag.Packs.Watch.Tests.Reading.Fakes;
using static Nagwag.Packs.Watch.Tests.Movements.Story.Room.PlayedVisit;

namespace Nagwag.Packs.Watch.Tests.Movements.Waking.Told;

/// <summary>A question about an earlier day has the kept photo that fits looked at again, found by code.</summary>
[FixtureLifeCycle(LifeCycle.InstancePerTestCase)]
public sealed class EarlierPhotoTests
{
    private const string Blue = "man in blue shirt";
    private const string Question = "what was the man in the blue shirt holding";

    private readonly PretendModel _model =
        PretendModel.Saying("""{"answer":"A torch.","can_tell":true,"sure":"sure"}""");
    private readonly Keeper _keeper = new();

    /// <summary>The photo goes to the Looking agent with the question, and only words and the time come back.</summary>
    [TestCase(Question)]
    [TestCase("what did the guy in the blue top do")]
    [TestCase("was the man with the blue shirt carrying a bag")]
    [TestCase("what was in the hands of the man in the blue shirt")]
    public async Task TheFittingPhoto_IsLookedAtWithTheQuestion(string question)
    {
        _keeper.Has("31 20-15", 1, "woman in red dress");
        _keeper.Has("31 20-15", 2, Blue);
        _keeper.Has("30 20-15", 3, Blue);

        var answer = await Ask(question);

        Assert.That(Sent(), Is.EqualTo(new byte[] { 2 }));
        Assert.That(_model.Asks.Single().Words(), Does.Contain(question));
        Assert.That(_model.Asks.Single().Options?.Tools ?? [], Is.Empty);
        Assert.That(answer, Does.Contain("A torch.").And.Contain("taken at 2026-12-31 20:15").And
            .Contain("outside-text").And.Not.Contain("other events"));
    }

    /// <summary>Nothing is looked at, and the AI hears why, when nobody fits or nobody can tell who is meant.</summary>
    [TestCase("what was the man in the green coat holding", "yesterday", "No kept photo fits.")]
    [TestCase("what was the man with the red cap holding", "yesterday", "No kept photo fits.")]
    [TestCase(Question, "last monday", "No kept photo fits.")]
    [TestCase(Question, "someday", "Nothing was looked up.")]
    [TestCase("what was he holding", "yesterday", "Nothing was read. It isn't clear whom they mean")]
    [TestCase("what was the black man in the blue shirt holding", "yesterday", "Nobody is looked for by origin")]
    [TestCase("what was the zulu man holding", "yesterday", "Nobody is looked for by origin")]
    public async Task WhereNothingFits_NothingIsGuessed(string question, string day, string why)
    {
        _keeper.Has("31 20-15", 1, Blue);

        Assert.That(await Ask(question, day), Does.StartWith(why));
        Assert.That(_model.Asks, Is.Empty);
    }

    /// <summary>The photo on which they held something goes, and then the one that shows them largest.</summary>
    [TestCase("a bag", 0.1, 1)]
    [TestCase("", 0.1, 2)]
    [TestCase("", 0.5, 3)]
    public async Task OfSeveral_TheOneThatTellsMost_IsTaken(string holdsOnTheFirst, double lastIsWide, byte taken)
    {
        _keeper.Has("31 20-15", 1, Blue, holdsOnTheFirst, 0.1);
        _keeper.Has("31 20-15", 2, Blue, "", 0.3);
        _keeper.Has("31 20-15", 3, Blue, "", lastIsWide);

        await Ask(Question);

        Assert.That(Sent(), Is.EqualTo(new[] { taken }));
    }

    /// <summary>When more events of that day fit, the AI is told so, since it may be somebody else.</summary>
    [Test]
    public async Task OtherEventsThatFitToo_AreSaid()
    {
        _keeper.Has("31 20-15", 1, Blue);
        _keeper.Has("31 21-30", 2, Blue);

        Assert.That(await Ask(Question), Does.Contain("other events").And.Contain(": 1."));
    }

    /// <summary>With photos off, or this message's reading used, no photo of an earlier day goes either.</summary>
    [TestCase(false, true, "Having a picture read is switched off")]
    [TestCase(true, false, "No new picture was taken and none was sent.")]
    public async Task TheSameRulesHold(bool hasReader, bool mayRead, string why)
    {
        _keeper.Has("31 20-15", 1, Blue);

        Assert.That(await Ask(Question, hasReader: hasReader, mayRead: mayRead), Does.StartWith(why));
        Assert.That(_model.Asks, Is.Empty);
    }

    /// <summary>Asked on the first day of the year, so yesterday is the last of the one before.</summary>
    private Task<string> Ask(string question, string day = "yesterday", bool hasReader = true, bool mayRead = true)
    {
        var clock = new FakeTimeProvider(new DateTimeOffset(2027, 1, 1, 8, 0, 0, TimeSpan.Zero));
        var reader = hasReader ? new PictureReader(_model, ReadingLimits.Default, TimeProvider.System) : null;
        return new AskToldPhotoTools(new WatchNotes(clock) { Keeper = _keeper }, reader, () => mayRead)
        {
            Clock = clock
        }.AskToldPhoto(question, day: day);
    }

    private byte[] Sent() => _model.Asks.Single().Messages.SelectMany(message => message.Contents)
        .OfType<DataContent>().Single().Data.ToArray();

    /// <summary>Keeps the photos a test says, each with one person, and finds them as the disk does.</summary>
    private sealed class Keeper : IPhotoKeeper, IKeptPictures
    {
        private readonly List<(DateTime At, FoundPhoto Photo)> _kept = [];

        /// <inheritdoc />
        public IKeptPictures Pictures => this;

        /// <summary>Keeps a photo of a day in December, its bytes the number alone.</summary>
        public void Has(string when, int number, string looks, string holds = "", double wide = 0.2)
        {
            var at = DateTime.ParseExact($"2026-12-{when}", "yyyy-MM-dd HH-mm", null);
            var (person, box) = (Who("man shirt blue none shoes ?", holds: holds), new ViewArea(0.1, 0.1, wide, 0.5));
            var sight = new KeptSight([new SpottedBox(SpottedKind.Person, box, 0.9)],
                new StoryReading(1, false, [person], [], "", ""));
            _kept.Add((at, new FoundPhoto($"{when}", number, $"{at:yyyy-MM-dd HH:mm}", looks,
                new EyePhoto(new[] { (byte)number }, "") { IsKept = true }, sight)));
        }

        /// <inheritdoc />
        public FoundPhotos Find(PhotoSearch search, CancellationToken cancellationToken) => new(EventLookUp.Read,
        [
            .. _kept.Where(one => search.What.Covers(one.At, one.At) && search.What.Fits(one.Photo.Words))
                .Select(one => one.Photo)
        ]);

        /// <inheritdoc />
        public Task<LossCause?> KeepAsync(PhotoEvent during, EyePhoto photo) => Task.FromResult<LossCause?>(null);

        /// <inheritdoc />
        public void NoteRead(WatchPhotoRead read)
        {
        }

        /// <inheritdoc />
        public void NoteLost(PhotoEvent during, IReadOnlyList<PhotoLoss> losses)
        {
        }

        /// <inheritdoc />
        public void KeepScene(PhotoScene scene)
        {
        }
    }
}

using Microsoft.Extensions.AI;
using Microsoft.Extensions.Time.Testing;
using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Packs.Watch.Movements.Keeping;
using Nagwag.Packs.Watch.Movements.Keeping.Finding;
using Nagwag.Packs.Watch.Movements.Keeping.Finding.Pictures;
using Nagwag.Packs.Watch.Movements.Keeping.Finding.Tools;
using Nagwag.Packs.Watch.Movements.Recording;
using Nagwag.Packs.Watch.Movements.Waking.Told;
using Nagwag.Packs.Watch.Movements.Waking.Told.Asking;
using Nagwag.Packs.Watch.Photos;
using Nagwag.Packs.Watch.Photos.Losing;
using Nagwag.Packs.Watch.Photos.Showing.Marked;
using Nagwag.Packs.Watch.Reading;
using Nagwag.Packs.Watch.Spotting.Boxes;
using Nagwag.Packs.Watch.Tests.Reading.Fakes;

namespace Nagwag.Packs.Watch.Tests.Movements.Keeping.Finding;

/// <summary>Kept photos on the person's screen, and a question about one of them.</summary>
[FixtureLifeCycle(LifeCycle.InstancePerTestCase)]
public sealed class KeptPhotoToolsTests
{
    private const string Question = "What does the man hold?";

    private readonly KeptScreen _screen = new();
    private readonly PretendModel _model =
        PretendModel.Saying("""{"answer":"A torch.","can_tell":true,"sure":"sure"}""");
    private readonly Keeper _keeper = new();
    private readonly PhotoOpener _opener;

    /// <summary>A chat with one screen, over the photos a test says are kept.</summary>
    public KeptPhotoToolsTests() => _opener = new PhotoOpener(_screen);

    /// <summary>The same photos open once for one message, and again for the next.</summary>
    [Test]
    public async Task OneMessage_OpensTheSamePhotosOnce()
    {
        var message = "first";
        _keeper.Has(1);
        var tools = Tools(() => message);

        await tools.ShowKeptPhotos();
        var again = await tools.ShowKeptPhotos();
        var opened = _screen.Handed.Count;
        message = "second";
        await tools.ShowKeptPhotos();

        Assert.That(again, Does.StartWith("These photos were opened for this message already"));
        Assert.That((opened, _screen.Handed.Count), Is.EqualTo((1, 2)));
    }

    /// <summary>Photos that don't open are said not to, whether one or several.</summary>
    [TestCase(1)]
    [TestCase(2)]
    public async Task PhotosThatDontOpen_AreSaidNotTo(int photos)
    {
        _screen.Shows = _ => Task.FromResult<string?>("It stayed dark.");
        _keeper.Has([.. Enumerable.Range(1, photos)]);

        Assert.That(await Tools().ShowKeptPhotos(), Does.StartWith("These photos fit, but they couldn't be opened"));
    }

    /// <summary>A time that is none, a number with no event and nothing kept each open nothing.</summary>
    [Test]
    public async Task WhatCantBeLookedFor_OpensNothing()
    {
        _keeper.Has(1);

        Assert.That(await Tools().ShowKeptPhotos(day: "someday"), Does.StartWith("Nothing was looked up."));
        Assert.That(await Tools().ShowKeptPhotos(number: 1), Does.StartWith("No kept photo has that event"));
        Assert.That(await new KeptPhotoTools(() => null, _opener, () => null).ShowKeptPhotos(),
            Does.StartWith("No events are kept here"));
        Assert.That(_screen.Handed, Is.Empty);
    }

    /// <summary>
    /// Somebody else in those clothes isn't who they asked for, so the AI hears of them and nothing opens by itself.
    /// </summary>
    [Test]
    public async Task SomebodyElseInThoseClothes_IsToldOfAndNotOpened()
    {
        _keeper.Has(1);

        var near = await Tools().ShowKeptPhotos(["lady in a blue dress"]);

        Assert.That(near, Does.StartWith("No kept photo fits all that they asked for").And.Contain("man blue shirt"));
        Assert.That(_screen.Handed, Is.Empty);
    }

    /// <summary>
    /// A time with words that fit nothing there opens its photo after all, and the AI hears that the words didn't fit.
    /// A time without a photo has none, and over a whole evening somebody else isn't opened in their place.
    /// </summary>
    [TestCase("20:15:02", "", "blue shirt", "These photos were handed", 1)]
    [TestCase("20:15:02", "", "the person that walked past the white wall", "The words asked for fit no photo", 1)]
    [TestCase("20:10", "20:20", "lady in a blue dress", "The words asked for fit no photo", 1)]
    [TestCase("18:00", "23:00", "lady in a blue dress", "No kept photo fits all that they asked for", 0)]
    [TestCase("20:16", "", "blue shirt", "No kept photo fits.", 0)]
    public async Task ATimeWithAPhoto_OpensIt_WhateverTheWords(string from, string to, string words, string told,
        int opened)
    {
        _keeper.Has(1);

        Assert.That(await Tools().ShowKeptPhotos([words], from: from, to: to), Does.StartWith(told));
        Assert.That(_screen.Handed, Has.Count.EqualTo(opened));
    }

    /// <summary>
    /// A dress asked for opens the blue shirt, and the AI hears that the program says so itself. By its own name it is
    /// nothing to tell of.
    /// </summary>
    [TestCase("blue dress", true)]
    [TestCase("blue top", false)]
    public async Task AGarmentByAnotherName_OpensAndIsToldOf(string words, bool isTold)
    {
        _keeper.Has(1);

        var told = await Tools().ShowKeptPhotos([words]);

        Assert.That(_screen.Handed, Has.Count.EqualTo(1));
        Assert.That(told.Contains("Garments with another name that were taken along: shirt."), Is.EqualTo(isTold));
    }

    /// <summary>
    /// A question right after one kept photo is about that one. An old photo never becomes "the newest", which a bare
    /// "show it" opens.
    /// </summary>
    [Test]
    public async Task AfterOnePhoto_TheQuestionIsAboutThatOne()
    {
        _keeper.Has(3);
        await Tools().ShowKeptPhotos();

        var answer = await Ask().AskToldPhoto(Question);

        Assert.That(Sent(), Is.EqualTo(new byte[] { 3 }));
        Assert.That(answer, Does.Contain("A torch.").And.Contain("31 December 20:15:03"));
        Assert.That(_opener.Newest.Last, Is.Null);
    }

    /// <summary>After several together nobody guesses which is meant; the event and number say it.</summary>
    [Test]
    public async Task AfterSeveral_TheQuestionNeedsTheEventAndNumber()
    {
        _keeper.Has(3);
        await Tools().ShowKeptPhotos();
        _keeper.Has(1, 2);
        _screen.TakesSeveral = true;
        await Tools().ShowKeptPhotos();

        var bare = await Ask().AskToldPhoto(Question);
        var asked = _model.Asks.Count;
        var named = await Ask().AskToldPhoto(Question, number: "2", eventName: "one");

        Assert.That(bare, Does.StartWith("Nothing was read. Several photos are open together"));
        Assert.That(asked, Is.Zero);
        Assert.That(Sent(), Is.EqualTo(new byte[] { 2 }));
        Assert.That(named, Does.Contain("It was taken at 2026-12-31 20:15:02").And.Contain("outside-text"));
    }

    /// <summary>With reading off, or this message's reading used, no kept photo goes to a model either.</summary>
    [TestCase(false, true, "Having a picture read is switched off")]
    [TestCase(true, false, "No new picture was taken and none was sent.")]
    public async Task AKeptPhoto_IsReadByTheSameRules(bool hasReader, bool mayRead, string why)
    {
        _keeper.Has(1);

        var answer = await Ask(hasReader, mayRead).AskToldPhoto(Question, number: "1", eventName: "one");

        Assert.That(answer, Does.StartWith(why));
        Assert.That(_model.Asks, Is.Empty);
    }

    /// <summary>A photo that isn't there costs no reading, and neither does an event with no number.</summary>
    [TestCase(9)]
    [TestCase(0)]
    public async Task APhotoThatIsntKept_CostsNoReading(int number)
    {
        _keeper.Has(1);

        var answer = await Ask().AskToldPhoto(Question, $"{number}", "one");

        Assert.That(answer, Does.StartWith("No kept photo has that event and number."));
        Assert.That(_model.Asks, Is.Empty);
    }

    private KeptPhotoTools Tools(Func<string?>? findMessage = null) =>
        new(() => _keeper, _opener, findMessage ?? (() => null)) { KeepForQuestion = true };

    /// <summary>The chat two days later, so an answer has the photo's date with its time.</summary>
    private AskToldPhotoTools Ask(bool hasReader = true, bool mayRead = true)
    {
        var clock = new FakeTimeProvider(new DateTimeOffset(2027, 1, 2, 8, 0, 0, TimeSpan.Zero));
        var reader = hasReader ? new PictureReader(_model, ReadingLimits.Default, TimeProvider.System) : null;
        return new AskToldPhotoTools(new WatchNotes(clock) { Keeper = _keeper }, reader, () => mayRead)
        {
            Opener = _opener
        };
    }

    /// <summary>The bytes of the one picture that went to the model.</summary>
    private byte[] Sent() => _model.Asks.Single().Messages.SelectMany(message => message.Contents)
        .OfType<DataContent>().Single().Data.ToArray();

    /// <summary>Keeps an event named "one" with the photos a test says.</summary>
    private sealed class Keeper : IPhotoKeeper, IKeptPictures
    {
        private int[] _numbers = [];

        /// <inheritdoc />
        public IKeptPictures Pictures => this;

        /// <summary>From now on these are kept.</summary>
        public void Has(params int[] numbers) => _numbers = numbers;

        /// <inheritdoc />
        public FoundPhotos Find(PhotoSearch search, CancellationToken cancellationToken) => new(EventLookUp.Read,
        [
            .. from number in _numbers
            where search.Number == 0 || search.Number == number
            where search.What.Words.Count == 0 || search.What.Fits("man blue shirt")
            let taken = new DateTimeOffset(2026, 12, 31, 20, 15, number, TimeSpan.Zero)
            where search.What.Covers(taken.DateTime, taken.DateTime)
            select new FoundPhoto("one", number, $"2026-12-31 20:15:0{number}", "man blue shirt",
                new EyePhoto(new[] { (byte)number }, "") { TakenAt = taken, IsKept = true },
                new KeptSight([new SpottedBox(SpottedKind.Person, new ViewArea(0.1, 0.2, 0.3, 0.4), 0.9)], null))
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

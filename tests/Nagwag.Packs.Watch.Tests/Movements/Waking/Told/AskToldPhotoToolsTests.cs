using Microsoft.Extensions.AI;
using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Packs.Watch.Marks;
using Nagwag.Pictures.Opening;
using Nagwag.Testing;
using Microsoft.Extensions.Time.Testing;
using Nagwag.Devices.Contract.Camera.Strip;
using Nagwag.Packs.Watch.Movements.Waking;
using Nagwag.Packs.Watch.Movements.Waking.Offering;
using Nagwag.Packs.Watch.Movements.Waking.Told;
using Nagwag.Packs.Watch.Movements.Waking.Told.Asking;
using Nagwag.Packs.Watch.Noticing;
using Nagwag.Packs.Watch.Photos;
using Nagwag.Packs.Watch.Photos.Showing;
using Nagwag.Packs.Watch.Photos.Showing.Marked;
using Nagwag.Packs.Watch.Reading;
using Nagwag.Packs.Watch.Tests.Photos.Asking;
using Nagwag.Packs.Watch.Tests.Reading.Fakes;

namespace Nagwag.Packs.Watch.Tests.Movements.Waking.Told;

/// <summary>A question about what the picture of something told shows: the kept photo is read again for it.</summary>
[FixtureLifeCycle(LifeCycle.InstancePerTestCase)]
public sealed class AskToldPhotoToolsTests
{
    private const string Question = "What does the man on the left hold?";

    private const string Answered = """{"answer":"A torch.","can_tell":true,"sure":"sure"}""";

    private readonly KeptScreen _screen = new();
    private readonly FakeTimeProvider _clock = new(new DateTimeOffset(2026, 12, 24, 19, 0, 0, TimeSpan.Zero));
    private readonly PretendModel _model = PretendModel.Saying(Answered);
    private readonly StagedCamera _camera = new();
    private readonly PhotoOpener _opener;
    private readonly WatchNotes _notes;
    private readonly OfferedPhotos _photos;
    private readonly EyePhoto _first = new(new byte[] { 1 }, "The first.");
    private readonly EyePhoto _second = new(new byte[] { 2 }, "The second.");
    private readonly EyePhoto _third = new(new byte[] { 3 }, "The third.");

    /// <summary>A chat whose waking has begun, with room for two photos.</summary>
    public AskToldPhotoToolsTests()
    {
        _opener = new PhotoOpener(_screen);
        _photos = new OfferedPhotos(WakeLimits.Default with { PhotosKept = 2 }, _screen, _opener);
        _notes = new WatchNotes(_clock) { Photos = _photos };
    }

    /// <summary>Whether the program still lets a picture be read for this message.</summary>
    private bool MayRead { get; set; } = true;

    /// <summary>The original of the latest requested photo is read even after a newer watch offer arrives.</summary>
    [Test]
    public async Task OpenedStill_IsReadWithoutANewCapture_EvenWhenAWatchPhotoIsOffered()
    {
        _clock.SetLocalTimeZone(TimeZoneInfo.CreateCustomTimeZone("East", TimeSpan.FromHours(2), "East", "East"));
        _clock.SetUtcNow(new DateTimeOffset(2027, 1, 10, 22, 0, 1, TimeSpan.Zero));
        _camera.Strip = StripReply.WithoutStrip(StripOutcome.NotPutOn);
        await OpenStillAsync();
        _camera.Clock.Advance(TimeSpan.FromSeconds(17));
        _camera.Still = [0xFF, 0xD8, 0xFF, 4, 5, 6, 0xFF, 0xD9];
        await OpenStillAsync();
        Tell("21:00", "I see man 1.", new OfferedPhoto(_third));

        const string question = "What time does the round wall clock show?";
        var answer = await Tools(() => true).AskToldPhoto(question);

        Assert.Multiple(() =>
        {
            Assert.That(answer, Does.Contain("10 January 20:00:17").And.Contain("A torch."));
            Assert.That(_model.Asks, Has.Count.EqualTo(1));
            Assert.That(_camera.Asks, Is.EqualTo(2));
            Assert.That(_photos.Count, Is.EqualTo(1));
        });
        Assert.That(Sent(), Is.EqualTo(_camera.Still));
        var asked = _model.Asks.Single();
        Assert.That(asked.Words(), Does.Contain(question));
        Assert.That(asked.Options?.Tools ?? [], Is.Empty);
    }

    /// <summary>A numbered note still selects its own photo and opening it replaces the on-demand selection.</summary>
    [TestCase(true)]
    [TestCase(false)]
    public async Task HistoricalPhoto_HasItsOwnNumberAndCanBecomeTheLastOpened(bool withNumber)
    {
        var note = new OfferedPhoto(_first);
        Tell("18:17", "I see man 1.", note);
        await OpenStillAsync();
        if (!withNumber) await _photos.TryShowAsync(note, CancellationToken.None);

        await Ask(number: withNumber ? 1 : 0);

        Assert.That(Sent(), Is.EqualTo(_first.Jpeg.ToArray()));
        Assert.That(_camera.Asks, Is.EqualTo(1));
        if (!withNumber) Assert.That(_opener.LastOpened().Original, Is.Null);
    }

    /// <summary>A stopped or skipped follow-up does not send the opened photo.</summary>
    [Test]
    public async Task OpenedStill_RequiresAReaderAndAllowance_AndHonorsStop()
    {
        await OpenStillAsync();
        var off = await new AskToldPhotoTools(_notes, reader: null, () => true).AskToldPhoto(Question);
        var denied = await Tools(() => false).AskToldPhoto(Question);
        var taken = 0;
        var stopped = new CancellationToken(canceled: true);
        Assert.ThrowsAsync<OperationCanceledException>(() =>
            Tools(() => ++taken > 0).AskToldPhoto(Question, cancellationToken: stopped));

        Assert.Multiple(() =>
        {
            Assert.That(off, Does.StartWith("Having a picture read is switched off"));
            Assert.That(denied, Does.Contain("Only one picture is read"));
            Assert.That(taken, Is.Zero);
            Assert.That(_model.Asks, Is.Empty);
            Assert.That(_camera.Asks, Is.EqualTo(1));
        });
    }

    /// <summary>Only a still successfully handed over with consent can be read later.</summary>
    [TestCase(false, true)]
    [TestCase(true, false)]
    public async Task AnUnretainedStill_IsUnavailableForQuestions(bool consent, bool opens)
    {
        if (!opens) _screen.Shows = _ => Task.FromResult<string?>("It stayed dark.");
        await OpenStillAsync(consent);

        var answer = await Ask();

        Assert.That(answer, Does.StartWith("Nothing was read."));
        Assert.That(_opener.LastOpened().Original, Is.Null);
        Assert.That(_model.Asks, Is.Empty);
        Assert.That(_camera.Asks, Is.EqualTo(1));
    }

    private Task<string> OpenStillAsync(bool keep = true)
    {
        var photographer = new EyePhotographer(_camera.OpenAsync, PhotoLimits.Default, _camera.Clock);
        return new PhotoTools(photographer, _screen, opener: _opener) { KeepForQuestion = keep }
            .ShowPhoto(CancellationToken.None);
    }

    /// <summary>
    /// Right after a shown photo no number is given: the photo they opened last is read, and with none opened the
    /// newest offered. The answer says which time it is about and is framed as somebody else's words.
    /// </summary>
    [TestCase(false, 2)]
    [TestCase(true, 1)]
    public async Task WithNoNumber_TheOpenedPhotoIsRead_ElseTheNewest(bool openedTheFirst, int read)
    {
        var first = new OfferedPhoto(_first);
        Tell("18:17", "I see man 1.", first);
        Tell("18:20", "I see man 2.", new OfferedPhoto(_second));
        if (openedTheFirst) await _photos.TryShowAsync(first, CancellationToken.None);

        var answer = await Ask();

        var at = openedTheFirst ? "18:17" : "18:20";
        Assert.Multiple(() =>
        {
            Assert.That(Sent(), Is.EqualTo(new[] { (byte)read }));
            Assert.That(answer, Does.StartWith("The kept photo was read again for their question.")
                .And.Contain($"It was taken at {at}").And.Contain("A torch.").And.Contain("outside-text"));
        });
    }

    /// <summary>Of the one person with a box a question is asked with them alone, cut larger.</summary>
    [TestCase("What is in their hands?", 1, true)]
    [TestCase("What does the man hold?", 1, true)]
    [TestCase("What time does the clock show?", 1, false)]
    [TestCase("What is in their hands?", 2, false)]
    [TestCase("What is in their hands?", 0, false)]
    public async Task OnePersonWithABox_IsCutLarger(string question, int boxes, bool isCut)
    {
        var whole = await File.ReadAllBytesAsync(
            RepositoryFolder.PathOf("src/Nagwag.Devices.Emulators/Camera/Pictures/night-001.jpg"));
        Tell("18:17", "I see man 1.", new OfferedPhoto(new EyePhoto(whole, ""), Boxes(boxes)));

        await Tools(() => true).AskToldPhoto(question);

        var sent = PictureSize.TryRead(Sent())!;
        Assert.That(sent.Height > sent.Width, Is.EqualTo(isCut));
        Assert.That(_model.Asks.Single().Words().Contains("one part of what the camera sees"), Is.EqualTo(isCut));
    }

    /// <summary>A photo that can't be cut is read whole.</summary>
    [Test]
    public async Task APhotoThatCantBeCut_IsReadWhole()
    {
        Tell("18:17", "I see man 1.", new OfferedPhoto(_first, Boxes(1)));

        await Tools(() => true).AskToldPhoto("What is in their hands?");

        Assert.That(Sent(), Is.EqualTo(new byte[] { 1 }));
    }

    /// <summary>
    /// With nothing opened the Eye's newest photo is the one, when it shows somebody, also if nobody was told of it.
    /// </summary>
    [TestCase(1, 3)]
    [TestCase(0, 1)]
    public async Task TheNewestPhotoWithSomebody_IsTakenBeforeAnOlderOffer(int boxes, int read)
    {
        Tell("18:17", "I see man 1.", new OfferedPhoto(_first));
        _opener.Newest.Note(new OfferedPhoto(_third with { CaptureSequence = 9, TakenAt = _clock.GetUtcNow() },
            Boxes(boxes)));

        await Ask();

        Assert.That(Sent(), Is.EqualTo(new[] { (byte)read }));
    }

    private static LabelledMarks Boxes(int count) => new(
    [
        .. Enumerable.Range(0, count).Select(at => new LabelledMark(
            new PhotoMark(new ViewArea(0.1 + at * 0.4, 0.2, 0.1, 0.6), MarkKind.Man, "", "", at), $"man {at + 1}"))
    ]);

    /// <summary>The number of a name they give picks its photo, and only the question goes with it.</summary>
    [Test]
    public async Task TheNumbersOwnPhoto_IsReadWithTheQuestion_AndOfNothingTold()
    {
        Tell("18:17", "Woman 2 walks to the gate.", new OfferedPhoto(_first));
        Tell("18:20", "I see man 1.", new OfferedPhoto(_second));

        await Ask(number: 1);

        var words = string.Join('\n', _model.Asks.Single().Messages.Select(message => message.Text));
        Assert.Multiple(() =>
        {
            Assert.That(Sent(), Is.EqualTo(new byte[] { 1 }));
            Assert.That(words, Does.Contain(Question).And.Not.Contain("Woman 2").And.Not.Contain("man 1."));
        });
    }

    /// <summary>A photo that was let go is said to be, and no other is read in its place.</summary>
    [TestCase(1)]
    [TestCase(0)]
    public async Task APhotoThatWasLetGo_IsSaidToBe_AndNothingIsRead(int number)
    {
        var first = new OfferedPhoto(_first);
        Tell("18:17", "I see man 1.", first);
        await _photos.TryShowAsync(first, CancellationToken.None);
        Tell("18:20", "I see man 2.", new OfferedPhoto(_second));
        Tell("18:31", "I see man 3.", new OfferedPhoto(_third));

        var answer = await Ask(number);

        Assert.Multiple(() =>
        {
            Assert.That(_model.Asks, Is.Empty);
            Assert.That(answer, Does.StartWith("Nothing was read. The photo of number 1, from 18:17, isn't kept"));
        });
    }

    /// <summary>With reading off, or a model that can't see, nothing goes and the person is told why.</summary>
    [TestCase(PictureSight.Yes, "Having a picture read is switched off")]
    [TestCase(PictureSight.No, "The AI model in use can't see pictures")]
    public async Task WithNoReader_NothingIsSent(PictureSight sight, string why)
    {
        Tell("18:17", "I see man 1.", new OfferedPhoto(_first));
        var tools = new AskToldPhotoTools(_notes, reader: null, () => true, sight);

        var answer = await tools.AskToldPhoto(Question);

        Assert.That(answer, Does.StartWith(why));
    }

    /// <summary>One picture is read for each message, shared with the other looks; a call past it says so.</summary>
    [Test]
    public async Task WhereThisMessagesReadingIsUsed_NothingIsSent()
    {
        Tell("18:17", "I see man 1.", new OfferedPhoto(_first));
        MayRead = false;

        var answer = await Ask();

        Assert.Multiple(() =>
        {
            Assert.That(_model.Asks, Is.Empty);
            Assert.That(answer, Does.StartWith("No new picture was taken and none was sent. Only one picture is read"));
        });
    }

    /// <summary>Nothing kept, and no question, each cost no reading.</summary>
    [TestCase("", "Nothing was read. Call again with their question")]
    [TestCase(Question, "Nothing was read. There is no kept photo")]
    public async Task WithNothingToReadOrNothingAsked_NoReadingIsTaken(string question, string said)
    {
        var taken = 0;
        var tools = Tools(() => ++taken > 0);

        var answer = await tools.AskToldPhoto(question);

        Assert.Multiple(() =>
        {
            Assert.That(answer, Does.StartWith(said));
            Assert.That(taken, Is.Zero);
        });
    }

    /// <summary>A reading that fails is told as DescribeView tells it: nobody knows what the picture shows.</summary>
    [Test]
    public async Task AReadingThatFails_SaysSo()
    {
        Tell("18:17", "I see man 1.", new OfferedPhoto(_first));
        var reader = new PictureReader(PretendModel.Saying("No form."), ReadingLimits.Default, TimeProvider.System);

        var answer = await new AskToldPhotoTools(_notes, reader, () => true).AskToldPhoto(Question);

        Assert.That(answer, Does.Not.Contain("No form.").And.Contain("isn't known"));
    }

    private AskToldPhotoTools Tools(Func<bool> tryTake) => new(_notes,
        new PictureReader(_model, ReadingLimits.Default, TimeProvider.System), tryTake)
    { Opener = _opener };

    private Task<string> Ask(int number = 0) => Tools(() => MayRead).AskToldPhoto(Question, $"{number}");

    /// <summary>The bytes of the one picture that went to the model.</summary>
    private byte[] Sent() => _model.Asks.Single().Messages.SelectMany(message => message.Contents)
        .OfType<DataContent>().Single().Data.ToArray();

    private void Tell(string at, string sentence, OfferedPhoto photo)
    {
        Assert.That(_photos.TryKeep(photo), Is.True);
        var time = TimeOnly.Parse(at, System.Globalization.CultureInfo.InvariantCulture);
        var when = new DateTimeOffset(2026, 12, 24, time.Hour, time.Minute, 0, TimeSpan.Zero);
        _notes.Add(new NewsOrigin(NoticingSensors.Radar, photo.Id), when, sentence);
    }
}

using Nagwag.Bench.Cli.Photos.Keeping;
using Nagwag.Bench.Cli.Photos.Keeping.Beside;
using Nagwag.Bench.Cli.Photos.Keeping.Index;
using Nagwag.Bench.Cli.Photos.Keeping.Late;
using Nagwag.Bench.Cli.Tests.Photos.Keeping.Finding;
using Nagwag.Bench.Testing.Pictures;
using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Packs.Watch.Movements.Keeping;
using Nagwag.Packs.Watch.Movements.Keeping.Finding;
using Nagwag.Packs.Watch.Movements.Keeping.Finding.Pictures;
using Nagwag.Packs.Watch.Movements.Recording;
using Nagwag.Packs.Watch.Movements.Recording.Finds;
using Nagwag.Packs.Watch.Noticing;
using Nagwag.Packs.Watch.Photos;
using Nagwag.Packs.Watch.Reading.People;
using Nagwag.Packs.Watch.Reading.People.Looks;
using Nagwag.Packs.Watch.Reading.Story;
using Nagwag.Packs.Watch.Reading.Story.Choices;
using Nagwag.Packs.Watch.Spotting.Boxes;

namespace Nagwag.Bench.Cli.Tests.Photos.Keeping.Beside;

/// <summary>A kept photo with somebody or something on it has a copy with boxes beside it, and no other has.</summary>
[FixtureLifeCycle(LifeCycle.InstancePerTestCase)]
public sealed class BoxedCopiesTests : IDisposable
{
    private static readonly PhotoEvent During =
        new(WrittenEvents.Photo(0).TakenAt!.Value, NoticingSensors.MotionSensor);

    private static readonly byte[] Picture = EvalPictures.Read(EvalPicture.Dog);

    private readonly WrittenEvents _written = new();

    /// <inheritdoc />
    public void Dispose() => _written.Dispose();

    private string Boxed => Path.Combine(_written.Folder, "with-boxes");

    /// <summary>
    /// Only the photos with an answer that has something to draw get a copy: not one with nobody, with a car too faint
    /// for a box, or that nobody looked at yet. Each plain photo stays byte for byte as it came.
    /// </summary>
    [Test]
    public async Task OnlyAPhotoWithSomebodyOrSomething_HasACopy()
    {
        await using (var kept = _written.Open())
        {
            EyePhoto[] photos = [.. Enumerable.Range(1, 5).Select(number => Photo(number))];
            foreach (var photo in photos) await kept.KeepAsync(During, photo);
            kept.NoteFound(photos[0], Somebody());
            kept.NoteFound(photos[1], new FoundInPhoto([]));
            kept.NoteFound(photos[2], ACar(0.2));
            kept.NoteFound(photos[3], ACar(0.9));
        }

        Assert.That(Copies(), Is.EqualTo(new[] { "photo-1.jpg", "photo-4.jpg" }));
        Assert.That(Directory.GetFiles(Path.Combine(_written.Folder, "photos")).Select(File.ReadAllBytes),
            Has.Exactly(5).Items.And.All.EqualTo(Picture));
    }

    /// <summary>The copy is the very picture that the same kept photo opens with from the chat.</summary>
    [Test]
    public async Task TheCopy_HasWhatShowMeDraws()
    {
        await using (var kept = _written.Open())
        {
            await kept.KeepAsync(During, Photo(1));
            kept.NoteFound(Photo(1), Somebody());
            var photo = Photo(2);
            await kept.KeepAsync(During, photo);
            kept.NoteFound(photo, Somebody());
        }

        var all = new PhotoSearch(new EventSearch(null, null, null, [], PeopleWanted.Any));
        var found = _written.Pictures.Find(all, CancellationToken.None).Photos;

        Assert.That(found, Has.Count.EqualTo(2), "a copy is no photo of its own");
        Assert.That(File.ReadAllBytes(Path.Combine(Boxed, "photo-2.jpg")),
            Is.EqualTo(found[1].Sight!.DrawOn(found[1].Photo)).And.Not.EqualTo(Picture));
    }

    /// <summary>A photo whose find comes once another event has begun gets its copy in its own event.</summary>
    [Test]
    public async Task ALateFind_IsDrawnInItsOwnEvent()
    {
        await using (var kept = _written.Open())
        {
            var photo = Photo(1);
            await kept.KeepAsync(During, photo);
            await kept.KeepAsync(During with { At = During.At.AddHours(1) }, Photo(2));
            kept.NoteFound(photo, Somebody());
        }

        Assert.That(Copies(), Is.EqualTo(new[] { "photo-1.jpg" }));
    }

    /// <summary>Clothes that are read once another event has begun are on the copy in the photo's event.</summary>
    [Test]
    public async Task ClothesThatComeLate_AreDrawnInTheirOwnEvent()
    {
        var area = new ViewArea(0.1, 0.3, 0.2, 0.6);
        var looks = new PersonLooks(ClothingKind.Shirt, ClothingColour.Blue, HatKind.Cap, ShoeKind.Boots,
            CarriedThing.Nothing);
        var man = new StoryPerson(new DescribedPerson(PersonWord.Man, looks, Like: null), StorySpot.Left, area, "",
            null)
        { IsInABox = true, HasOwnBox = true };
        await using (var kept = _written.Open())
        {
            var photo = Photo(1);
            await kept.KeepAsync(During, photo);
            kept.NoteFound(photo, Somebody());
            await kept.KeepAsync(During with { At = During.At.AddHours(1) }, Photo(2));
            kept.NoteRead(new WatchPhotoRead(photo, WatchPhotoStage.Story, null, "a man", 1)
            {
                Story = new StoryReading(1, WritingToYou: false, [man], [], "", ""),
                Names = ["man 1"]
            });
        }

        var all = new PhotoSearch(new EventSearch(null, null, null, [], PeopleWanted.Any));
        var opened = _written.Pictures.Find(all, CancellationToken.None).Photos[0];
        Assert.That(KeptEvent.Read(_written.Agents)!.Photos.Single().Readings, Has.Count.EqualTo(1));
        Assert.That(File.ReadAllBytes(Path.Combine(Boxed, "photo-1.jpg")),
            Is.EqualTo(opened.Sight!.DrawOn(opened.Photo)));
    }

    /// <summary>
    /// An event whose copy and strip made way for photos still reads and opens with its boxes, and gets neither of them
    /// back when the program starts again.
    /// </summary>
    [Test]
    public async Task AnEventWithoutItsCopies_StillReadsAndOpens()
    {
        await using (var kept = _written.Open())
        {
            var photo = Photo(1);
            await kept.KeepAsync(During, photo);
            kept.NoteFound(photo, Somebody());
            kept.NoteRead(new WatchPhotoRead(photo, WatchPhotoStage.Action, null, "walks to the gate", 1)
            {
                Action = new WatchActionRead(new byte[] { 7 }, [], null)
            });
        }

        var strips = Path.Combine(_written.Folder, "strips");
        Assert.That((Copies().Length, Directory.GetFiles(strips).Length), Is.EqualTo((1, 1)));
        var all = new DirectoryInfo(_written.Folder).GetFiles("*", SearchOption.AllDirectories);
        var room = all.Sum(file => file.Length) - new FileInfo(Path.Combine(Boxed, "photo-1.jpg")).Length - 1;
        new EventShelf(_written.Root, TimeSpan.FromDays(9999), room, TimeProvider.System).Clean(open: null);
        await using (_written.Open())
        {
        }

        var any = new PhotoSearch(new EventSearch(null, null, null, [], PeopleWanted.Any));
        var opened = _written.Pictures.Find(any, CancellationToken.None).Photos.Single();
        Assert.That((Copies().Length, Directory.GetFiles(strips).Length), Is.EqualTo((0, 0)));
        Assert.That(opened.Sight!.DrawOn(opened.Photo), Is.Not.Null.And.Not.EqualTo(Picture));
        Assert.That(_written.Read(), Does.Contain("walks to the gate"));
    }

    /// <summary>An event of before gets no folder and no file when something is found on it as it opens.</summary>
    [Test]
    public async Task AnEventOfBefore_IsLeftAsItWas()
    {
        _written.PlantThings("21-00-00", (["car"], null, null));
        var folder = Path.Combine(_written.Root, "2026-12-31", "21-00-00");
        await using (var kept = _written.Open())
        {
            var all = new PhotoSearch(new EventSearch(null, null, null, [], PeopleWanted.Any));
            var old = kept.Pictures.Find(all, CancellationToken.None).Photos.Single();
            kept.Pictures.NoteFound(old, ACar(0.9));
        }

        Assert.That(Directory.GetDirectories(folder), Is.Empty);
    }

    /// <summary>
    /// A hundred finds at once push no photo out while their copies are drawn, and a strip that comes meanwhile isn't
    /// held up behind them.
    /// </summary>
    [Test]
    public async Task ManyCopies_HoldUpNoPhotoAndNoStrip()
    {
        await using var kept = _written.Open();
        List<EyePhoto> photos = [.. Enumerable.Range(1, 100).Select(number => Photo(number))];
        foreach (var photo in photos) Assert.That(await kept.KeepAsync(During, photo), Is.Null);
        foreach (var photo in photos) kept.NoteFound(photo, Somebody());
        kept.NoteRead(new WatchPhotoRead(photos[0], WatchPhotoStage.Action, null, "walks", 1)
        {
            Action = new WatchActionRead(new byte[] { 7 }, [], null)
        });

        for (var number = 101; number <= 140; number++)
            Assert.That(await kept.KeepAsync(During, Photo(number)), Is.Null);

        var strip = Path.Combine(_written.Folder, "strips", "strip-1.jpg");
        Assert.That(() => File.Exists(strip), Is.True.After(10_000, 10));
        Assert.That(Copies(), Has.Length.LessThan(100), "the strip went before the rest");
    }

    /// <summary>What was found and then read anew while it waited is drawn once, with the newest.</summary>
    [Test]
    public async Task WhatIsReadMeanwhile_IsDrawnWithIt()
    {
        await _written.WriteAsync();
        await File.WriteAllBytesAsync(Path.Combine(_written.Folder, "photos", "photo-1.jpg"), Picture);
        var shelf = new EventShelf(_written.Root, TimeSpan.FromDays(7), long.MaxValue, TimeProvider.System);
        var drawn = 0;
        using var goOn = new ManualResetEventSlim();
        var file = new PhotoFile(_written.Folder, 1);
        var kept = new KeptPhoto("photo-1.jpg", During.At, false, []);
        await using (var copies = new EventCopies(shelf, _ => { }) { FindFree = Hold })
        {
            copies.KeepStrip(file, new byte[] { 7 });
            Assert.That(() => Volatile.Read(ref drawn), Is.EqualTo(1).After(5000, 5), "the strip is being written");
            copies.Draw(file, kept.With(Somebody()));
            copies.Draw(file, kept.With(ACar(0.9)));
            goOn.Set();
        }

        Assert.That(drawn, Is.EqualTo(2), "one strip and one copy");

        long Hold(string folder)
        {
            Interlocked.Increment(ref drawn);
            goOn.Wait(TimeSpan.FromSeconds(30));
            return long.MaxValue;
        }
    }

    private string[] Copies() => [.. Directory.GetFiles(Boxed).Select(Path.GetFileName).Order().OfType<string>()];

    private static FoundInPhoto Somebody() =>
        new([PhotoFind.Of(new SpottedBox(SpottedKind.Person, new ViewArea(0.1, 0.3, 0.2, 0.6), 0.87))]);

    private static FoundInPhoto ACar(double sure) =>
        new([], [new PhotoFind("car", sure, new ViewArea(0.4, 0.2, 0.3, 0.4))]);

    private static EyePhoto Photo(long number) => WrittenEvents.Photo(number) with { Jpeg = Picture };
}

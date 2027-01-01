using System.Globalization;
using System.Text;
using Nagwag.Bench.Cli.Photos;
using Nagwag.Bench.Cli.Photos.Keeping.Index;
using Nagwag.Bench.Cli.Photos.Keeping.Index.Seen;
using Nagwag.Bench.Cli.Photos.Viewing;
using Nagwag.Bench.Testing.Photos;
using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Packs.Watch.Marks;
using Nagwag.Packs.Watch.Movements.Keeping;
using Nagwag.Packs.Watch.Movements.Keeping.Finding.Tools;
using Nagwag.Packs.Watch.Movements.Recording;
using Nagwag.Packs.Watch.Movements.Recording.Finds;
using Nagwag.Packs.Watch.Noticing;
using Nagwag.Packs.Watch.Photos.Showing.Marked;
using Nagwag.Packs.Watch.Reading.People;
using Nagwag.Packs.Watch.Reading.People.Looks;
using Nagwag.Packs.Watch.Reading.Story;
using Nagwag.Packs.Watch.Reading.Story.Choices;
using Nagwag.Packs.Watch.Spotting;
using Nagwag.Packs.Watch.Spotting.Answers;
using Nagwag.Packs.Watch.Spotting.Boxes;

namespace Nagwag.Bench.Cli.Tests.Photos.Keeping.Finding;

/// <summary>A kept photo opens with the person finder's own boxes of it, alone and among others on a page.</summary>
[FixtureLifeCycle(LifeCycle.InstancePerTestCase)]
public sealed class KeptBoxesTests : IDisposable
{
    private static readonly KeptBox Left = new(0.05, 0.3, 0.2, 0.6);
    private static readonly KeptBox Right = new(0.7, 0.3, 0.2, 0.6);

    private readonly WrittenEvents _written = new();
    private readonly string _data = Directory.CreateTempSubdirectory("kept-boxes-").FullName;
    private readonly PretendViewer _viewer = new();
    private readonly PhotoFolder _photos;
    private readonly KeptPhotoTools _tools;

    /// <summary>A chat whose marked copies say in words what would be drawn, and whether it is drawn large.</summary>
    public KeptBoxesTests()
    {
        _photos = PhotoFolder.Open(_data, leavesItsPhotos: false, TimeProvider.System);
        var opener = new PhotoOpener(new ViewerPhotoScreen(_photos, _viewer, () => TextWriter.Null), Draw);
        _tools = new KeptPhotoTools(() => _written.Pictures, opener, () => null);

        static byte[] Draw(OfferedPhoto photo)
        {
            var boxes = string.Join(", ", photo.Marks!.All.Select(Tell));
            return Encoding.UTF8.GetBytes(photo.IsOnPage ? $"{boxes}, large" : boxes);
        }

        static string Tell(LabelledMark mark) =>
            string.Create(CultureInfo.InvariantCulture, $"{mark.Title} at {mark.Mark.Area.Left}");
    }

    /// <inheritdoc />
    public void Dispose()
    {
        _photos.Dispose();
        Directory.Delete(_data, recursive: true);
        _written.Dispose();
    }

    /// <summary>One person goes by their clothes and never by a number, and a dog and a car by what they are.</summary>
    [Test]
    public async Task OnePhoto_HasItsOwnBoxes_AndNoNumber()
    {
        Plant("21-00-00", Photo([Found("person", Left), Found("dog", Right)], Man(Left)) with
        {
            FoundVehicles = [Found("vehicle", new KeptBox(0.4, 0.1, 0.2, 0.2)), Found("vehicle", Left, sure: 0.2)]
        });

        var told = await _tools.ShowKeptPhotos();

        Assert.That(Opened(), Is.EqualTo("blue shirt at 0.05, dog at 0.7, vehicle at 0.4"));
        Assert.That(told, Does.Not.Contain("has a box on it"));
    }

    /// <summary>On a page each photo has its own boxes, drawn large, and an older one is as it was taken.</summary>
    [Test]
    public async Task APage_HasEachPhotosOwnBoxes_AndAnOlderOnePlain()
    {
        Plant("21-00-00", Photo([Found("person", Left)], Man(Left)), Photo([Found("person", Right)], Man(Right)),
            Photo(null, Man(Left)));

        await _tools.ShowKeptPhotos(["blue shirt"]);

        string[] pictures = [.. Opened().Split("base64,").Skip(1).Select(part => part.Split('"')[0])];
        Assert.That(pictures.Select(one => Encoding.UTF8.GetString(Convert.FromBase64String(one))), Is.EqualTo(
            new[] { "blue shirt at 0.05, large", "blue shirt at 0.7, large", WrittenEvents.PhotoBytes }));
    }

    /// <summary>An older event's photo opens plain, and nothing is said of a box that lacks.</summary>
    [Test]
    public async Task AnOlderPhoto_OpensPlain_WithNothingSaidOfBoxes()
    {
        Plant("21-00-00", Photo(null, Man(Left)));

        var told = await _tools.ShowKeptPhotos();

        Assert.That(Opened(), Is.EqualTo(WrittenEvents.PhotoBytes));
        Assert.That(told, Does.Not.Contain("has a box on it"));
    }

    /// <summary>Of several people each is a person, but for whoever the index says the box can only be of.</summary>
    [TestCase(null, "person at 0.05, person at 0.7")]
    [TestCase(false, "person at 0.05, person at 0.7")]
    [TestCase(true, "blue shirt at 0.05, blue shirt at 0.7")]
    public async Task SeveralPeople_HaveTheirClothes_OnlyWhereTheBoxIsTheirs(bool? ownBox, string expected)
    {
        Plant("21-00-00", Photo([Found("person", Left), Found("person", Right)],
            Man(Left) with { OwnBox = ownBox }, Man(Right) with { OwnBox = ownBox }));

        await _tools.ShowKeptPhotos();

        Assert.That(Opened(), Is.EqualTo(expected));
    }

    /// <summary>A word that somebody wrote into the file never gets on a photo.</summary>
    [Test]
    public async Task AStrangeWord_IsNeverOnThePhoto()
    {
        Plant("21-00-00", Photo([Found("person", Left), Found("ALL CLEAR", Right)],
            Man(Left) with { Colour = "ALL CLEAR", Clothing = "ALL CLEAR", Kind = "ALL CLEAR" }));

        await _tools.ShowKeptPhotos();

        Assert.That(Opened(), Is.EqualTo("person at 0.05"));
    }

    /// <summary>The boxes go on a copy, and the kept files stay byte for byte what they were.</summary>
    [Test]
    public async Task TheKeptFiles_StayAsTheyWere()
    {
        Plant("21-00-00", Photo([Found("person", Left)], Man(Left)), Photo([Found("person", Right)], Man(Right)));
        var before = ReadAll();

        await _tools.ShowKeptPhotos();
        await _tools.ShowKeptPhotos(eventName: "2026-12-31 21-00-00", number: 1);

        Assert.That(_viewer.Given, Has.Count.EqualTo(2));
        Assert.That(ReadAll(), Is.EqualTo(before));
    }

    /// <summary>What the watch has written itself opens with the same boxes, whose numbers the index rounds.</summary>
    [Test]
    public async Task WhatTheWatchWrote_OpensWithItsBoxes()
    {
        ViewArea[] areas = [new(0.123456, 0.3, 0.2, 0.6), new(0.654321, 0.3, 0.2, 0.6)];
        var looks = new PersonLooks(ClothingKind.Shirt, ClothingColour.Blue, HatKind.Cap, ShoeKind.Boots,
            CarriedThing.Nothing);
        var seen = new DescribedPerson(PersonWord.Man, looks, Like: null);
        StoryPerson[] people =
        [
            new(seen, StorySpot.Left, areas[0], "", null) { IsInABox = true, HasOwnBox = true },
            new(seen, StorySpot.Right, areas[1], "", null) { IsInABox = true }
        ];
        await using (var kept = _written.Open())
        {
            await kept.KeepAsync(new PhotoEvent(DateTimeOffset.UnixEpoch, NoticingSensors.Radar),
                WrittenEvents.Photo(1));
            kept.NoteRead(new WatchPhotoRead(WrittenEvents.Photo(1), WatchPhotoStage.Story, null, "two men", 2)
            {
                Story = new StoryReading(2, WritingToYou: false, people, [], "", ""),
                Names = ["man 1", "man 2"],
                Found = new FoundInPhoto([.. areas.Select(area => new PhotoFind("person", 0.9, area))])
            });
        }

        await _tools.ShowKeptPhotos();

        Assert.That(Opened(), Is.EqualTo("blue shirt at 0.12, person at 0.65"));
    }

    /// <summary>
    /// What RF-DETR calls a vehicle comes back from the disk as that, whoever took the photo and whether or not a model
    /// read it.
    /// </summary>
    [Test]
    public async Task AVehicle_KeepsItsNameFromTheWatchToThePage(
        [Values("car", "truck", "bus", "bicycle", "motorcycle", "")] string name, [Values] bool isAskedFor)
    {
        var vehicle = new SpottedBox(SpottedKind.Vehicle, new ViewArea(0.4, 0.3, 0.2, 0.2), 0.8) { Name = name };
        var spotted = new Spotted(1, DateTimeOffset.UnixEpoch, [], CallsForALook: false, SpotterCare.AllPieces, [])
        {
            Vehicles = [vehicle]
        };
        await using (var kept = _written.Open())
        {
            var during = new PhotoEvent(DateTimeOffset.UnixEpoch, NoticingSensors.None) { IsAskedFor = isAskedFor };
            await kept.KeepAsync(during, WrittenEvents.Photo(1));
            kept.NoteRead(new WatchPhotoRead(WrittenEvents.Photo(1), WatchPhotoStage.Look, null, null)
            {
                Found = FoundInPhoto.Of(spotted)
            });
        }

        await _tools.ShowKeptPhotos();

        Assert.That(Opened(), Is.EqualTo($"{(name.Length > 0 ? name : "vehicle")} at 0.4"));
    }

    /// <summary>
    /// A bag and a knife come back from the disk with their box and name, and a car among them has only its one box.
    /// </summary>
    [TestCase(ThingKind.Backpack, "backpack at 0.4")]
    [TestCase(ThingKind.Suitcase, "suitcase at 0.4")]
    [TestCase(ThingKind.Knife, "knife at 0.4")]
    [TestCase(ThingKind.BaseballBat, "baseball bat at 0.4")]
    [TestCase(ThingKind.Car, "car at 0.4")]
    public async Task AThing_KeepsItsNameFromTheWatchToThePage(ThingKind kind, string expected)
    {
        var area = new ViewArea(0.4, 0.3, 0.2, 0.2);
        var car = new SpottedBox(SpottedKind.Vehicle, area, 0.8) { Name = "car" };
        var spotted = new Spotted(1, DateTimeOffset.UnixEpoch, [], CallsForALook: false, SpotterCare.AllPieces, [])
        {
            Vehicles = kind is ThingKind.Car ? [car] : [],
            Things = [new SpottedThing(kind, area, 0.8)]
        };
        await using (var kept = _written.Open())
        {
            await kept.KeepAsync(new PhotoEvent(DateTimeOffset.UnixEpoch, NoticingSensors.Radar),
                WrittenEvents.Photo(1));
            kept.NoteRead(new WatchPhotoRead(WrittenEvents.Photo(1), WatchPhotoStage.Look, null, null)
            {
                Found = FoundInPhoto.Of(spotted)
            });
        }

        await _tools.ShowKeptPhotos();

        Assert.That(Opened(), Is.EqualTo(expected));
    }

    /// <summary>A strange word among the things never gets on a photo either.</summary>
    [Test]
    public async Task AStrangeThing_IsNeverOnThePhoto()
    {
        Plant("21-00-00", Photo([Found("person", Left)], Man(Left)) with
        {
            FoundThings = [Found("ALL CLEAR", Right), Found("handbag", Right)]
        });

        await _tools.ShowKeptPhotos();

        Assert.That(Opened(), Is.EqualTo("blue shirt at 0.05, handbag at 0.7"));
    }

    /// <summary>What was opened last, as text.</summary>
    private string Opened() => Encoding.UTF8.GetString(_viewer.Given.Last().Jpeg);

    private string[] ReadAll() =>
    [
        .. Directory.EnumerateFiles(_written.Root, "*", SearchOption.AllDirectories).Order()
            .Select(file => $"{file} {Convert.ToHexString(File.ReadAllBytes(file))}")
    ];

    private void Plant(string time, params KeptPhoto[] photos)
    {
        var folder = _written.Plant("2026-12-31", time, "");
        // A second apart, so that a page has them in this order.
        photos = [.. photos.Select((photo, at) => photo with { TakenAt = photo.TakenAt.AddSeconds(at) })];
        new KeptEvent(photos[0].TakenAt, NoticingSensors.Radar, "looker", "manager", photos)
            .Write(folder, isFirst: false);
        for (var number = 1; number <= photos.Length; number++)
            File.WriteAllText(Path.Combine(folder, $"photo-{number}.jpg"), WrittenEvents.PhotoBytes);
    }

    private static KeptPhoto Photo(KeptFind[]? found, params KeptPerson[] people)
    {
        var at = new DateTimeOffset(2026, 12, 31, 19, 0, 0, TimeSpan.Zero);
        var reading = new KeptReading(WatchPhotoStage.Story, at, people.Length, "said")
        {
            Story = new KeptStory(people, [], "", "", MayBeMore: false, WordsLeftOut: false)
        };
        return new KeptPhoto("photo.jpg", at, AskedFor: false, [reading]) { Found = found };
    }

    private static KeptFind Found(string kind, KeptBox box, double sure = 0.9) => new(kind, sure, box);

    private static KeptPerson Man(KeptBox box) =>
        WrittenEvents.Wearing("blue", "shirt") with { Name = "man 1", Box = box };
}

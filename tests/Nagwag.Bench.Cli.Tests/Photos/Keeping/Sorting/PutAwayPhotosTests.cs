using Microsoft.Extensions.Time.Testing;
using Nagwag.Bench.Cli.Photos.Keeping;
using Nagwag.Bench.Cli.Photos.Keeping.Index;
using Nagwag.Bench.Cli.Photos.Keeping.Index.Staying;
using Nagwag.Bench.Cli.Photos.Keeping.Saving;
using Nagwag.Bench.Cli.Starting.Sections.Keeping;
using Nagwag.Packs.Watch.Movements.Recording;
using Nagwag.Packs.Watch.Noticing;
using Nagwag.Packs.Watch.Spotting.Verdicts;

namespace Nagwag.Bench.Cli.Tests.Photos.Keeping.Sorting;

/// <summary>
/// The next start of the program brings the files of an earlier event where its index says they belong, also when the
/// program before it stopped halfway.
/// </summary>
[FixtureLifeCycle(LifeCycle.InstancePerTestCase)]
public sealed class PutAwayPhotosTests : IDisposable
{
    private const string Event = "2026-12-31/18-15-03";

    private static readonly DateTimeOffset Began = new(2026, 12, 31, 18, 15, 3, TimeSpan.Zero);
    private static readonly DateTimeOffset Away = Began.AddMinutes(2);

    /// <summary>A photo that was judged, with nothing on it.</summary>
    private static readonly KeptPhoto Empty = new("photo.jpg", Began, AskedFor: false, [])
    {
        Stays = KeepReason.Nothing
    };

    private static readonly KeptPhoto WithSomebody = Empty with { Stays = KeepReason.Person };

    private readonly string _root = Directory.CreateTempSubdirectory("put-away-").FullName;
    private readonly FakeTimeProvider _clock = new(Began.AddMinutes(20));

    /// <summary>The folder goes, with whatever a test left in it.</summary>
    public void Dispose() => Directory.Delete(_root, recursive: true);

    /// <summary>
    /// The program stopped after it wrote that the photos go, when it had moved only the first. The next start moves
    /// the other, and both keep their number and the time they were put away.
    /// </summary>
    [Test]
    public async Task AMoveThatBrokeOff_IsFinishedByTheNextStart([Values] bool isOn)
    {
        Plant([Empty with { PutAwayAt = Away }, WithSomebody, Empty with { PutAwayAt = Away }]);
        Directory.CreateDirectory(InEmpty(""));
        File.Move(InEvent("photos/photo-1.jpg"), InEmpty("photo-1.jpg"));

        await StartAsync(isOn);

        Assert.That(FilesIn("photos"), Is.EqualTo(new[] { "photo-2.jpg" }));
        Assert.That(FilesInEmpty(), Is.EqualTo(new[] { "photo-1.jpg", "photo-3.jpg" }));
        Assert.That(File.GetLastWriteTimeUtc(InEmpty("photo-3.jpg")), Is.EqualTo(Away.UtcDateTime));
        Assert.That(Read().Select(photo => photo.PutAwayAt), Is.EqualTo(new DateTimeOffset?[] { Away, null, Away }));
    }

    /// <summary>An event whose program was stopped before it was judged is judged by the next start.</summary>
    [Test]
    public async Task AnEventNobodyJudged_IsJudgedByTheNextStart()
    {
        var notJudged = Empty with
        {
            Stays = null,
            Found = [],
            FoundVehicles = [],
            FoundFaintPerson = false,
            PlacesLooked = 6,
            Looker = ModelSaid.Nobody
        };
        Plant([notJudged, notJudged with { Looker = null }]);

        await StartAsync(isOn: true);

        Assert.That(Read().Select(photo => photo.Stays),
            Is.EqualTo(new KeepReason?[] { KeepReason.Nothing, KeepReason.NotChecked }));
        Assert.That(FilesInEmpty(), Is.EqualTo(new[] { "photo-1.jpg" }));
        Assert.That(FilesIn("photos"), Is.EqualTo(new[] { "photo-2.jpg" }));
    }

    /// <summary>
    /// With the setting off again no more photos go. Nor do they from an event of before it was on, or from one that
    /// another window may still be writing.
    /// </summary>
    [TestCase(false, true, 20)]
    [TestCase(true, false, 20)]
    [TestCase(true, true, 5)]
    public async Task WhereTheWishDoesntReach_EveryPhotoStays(bool isOn, bool isOfTheWish, int minutesAgo)
    {
        Plant([Empty with { TakenAt = _clock.GetUtcNow().AddMinutes(-minutesAgo) }], isOfTheWish);

        await StartAsync(isOn);

        Assert.That((FilesIn("photos").Length, FilesInEmpty().Length), Is.EqualTo((1, 0)));
        Assert.That(Read()[0].PutAwayAt, Is.Null);
    }

    /// <summary>A photo something turned out to be on after all comes back, and is an ordinary photo again.</summary>
    [Test]
    public async Task APhotoWithSomebodyAfterAll_ComesBack()
    {
        Plant([WithSomebody with { PutAwayAt = Away }, Empty with { PutAwayAt = Away }]);
        Directory.CreateDirectory(InEmpty(""));
        foreach (var photo in new[] { "photo-1.jpg", "photo-2.jpg" })
            File.Move(InEvent($"photos/{photo}"), InEmpty(photo));

        await StartAsync(isOn: true);

        Assert.That((FilesIn("photos").Single(), FilesInEmpty().Single()), Is.EqualTo(("photo-1.jpg", "photo-2.jpg")));
        Assert.That(Read().Select(photo => photo.PutAwayAt), Is.EqualTo(new DateTimeOffset?[] { null, Away }));
    }

    /// <summary>
    /// A strip goes once all its photos have gone, and stays with one that stays, or when nobody knows its photos. The
    /// copy of an empty photo with boxes doesn't stay behind.
    /// </summary>
    [Test]
    public async Task AStrip_GoesWithTheLastOfItsPhotos()
    {
        Plant([WithSomebody, Empty, OnStrip(3, [1, 2, 3]), OnStrip(4, [2, 3, 4]), OnStrip(5, null)]);
        foreach (var number in new[] { 3, 4, 5 }) File.WriteAllText(InEvent($"strips/strip-{number}.jpg"), "strip");
        foreach (var number in new[] { 1, 4 }) File.WriteAllText(InEvent($"with-boxes/photo-{number}.jpg"), "copy");

        await StartAsync(isOn: true);

        Assert.That(FilesIn("photos"), Is.EqualTo(new[] { "photo-1.jpg" }));
        Assert.That(FilesIn("strips"), Is.EqualTo(new[] { "strip-3.jpg", "strip-5.jpg" }));
        Assert.That(FilesIn("with-boxes"), Is.EqualTo(new[] { "photo-1.jpg" }));
        Assert.That(FilesInEmpty(), Does.Contain("strip-4.jpg").And.Not.Contain("strip-3.jpg"));
    }

    /// <summary>A photo somebody has open waits for a later hour, and holds up no other.</summary>
    [Test]
    [Platform("Win")]
    public async Task APhotoSomebodyLooksAt_GoesLater()
    {
        Plant([Empty, Empty]);
        using (File.Open(InEvent("photos/photo-1.jpg"), FileMode.Open, FileAccess.Read, FileShare.Read))
            await StartAsync(isOn: true);
        Assert.That(FilesInEmpty(), Is.EqualTo(new[] { "photo-2.jpg" }));

        await StartAsync(isOn: true);

        Assert.That(FilesInEmpty(), Is.EqualTo(new[] { "photo-1.jpg", "photo-2.jpg" }));
    }

    /// <summary>An empty photo that was the newest on this strip, which had these photos on it.</summary>
    private static KeptPhoto OnStrip(int number, int[]? photos)
    {
        var reading = new KeptReading(WatchPhotoStage.Action, Began, 0, "nobody");
        return Empty with { Readings = [reading.WithStrip($"strip-{number}.jpg", photos)] };
    }

    private void Plant(KeptPhoto[] photos, bool isOfTheWish = true)
    {
        var paths = EventPaths.OfNew(Path.Combine(_root, Event));
        foreach (var folder in paths.Folders) Directory.CreateDirectory(folder);
        new KeptEvent(Began, NoticingSensors.Radar, "looker", "manager", photos) { KeepsOnlyFinds = isOfTheWish }
            .Write(paths.Agents, isFirst: true);
        for (var number = 1; number <= photos.Length; number++) File.WriteAllText(paths.Photo(number), "photo");
    }

    /// <summary>Starts the program's keeping, which looks at what is there, and ends it again.</summary>
    private async Task StartAsync(bool isOn)
    {
        var options = new KeptPhotosOptions
        {
            Folder = _root,
            OnlyPeopleCarsAnimals = isOn
        };
        await using var kept = new KeptPhotos(options, _root, ("looker", "manager"), _clock);
        _clock.Advance(TimeSpan.FromSeconds(1));
    }

    private IReadOnlyList<KeptPhoto> Read() => KeptEvent.Read(InEvent("agents"))!.Photos;

    private string InEvent(string file) => Path.Combine(_root, Event, file);

    private string InEmpty(string file) => Path.Combine(_root, "empty-photos", Event, file);

    private string[] FilesIn(string folder) => NamesIn(InEvent(folder));

    private string[] FilesInEmpty() => NamesIn(InEmpty(""));

    private static string[] NamesIn(string folder) => Directory.Exists(folder)
        ? [.. Directory.GetFiles(folder).Select(file => Path.GetFileName(file)).Order(StringComparer.Ordinal)]
        : [];
}

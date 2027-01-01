using Nagwag.Bench.Cli.Photos;
using Nagwag.Bench.Cli.Photos.Keeping.Index;
using Nagwag.Bench.Cli.Photos.Keeping.Index.Seen;
using Nagwag.Bench.Cli.Photos.Viewing;
using Nagwag.Bench.Testing.Photos;
using Nagwag.Devices.Contract.Camera.Strip;
using Nagwag.Packs.Watch.Movements.Keeping;
using Nagwag.Packs.Watch.Movements.Keeping.Finding;
using Nagwag.Packs.Watch.Movements.Keeping.Finding.Pictures;
using Nagwag.Packs.Watch.Movements.Keeping.Finding.Tools;
using Nagwag.Packs.Watch.Noticing;
using Nagwag.Packs.Watch.Photos.Showing.Marked;

namespace Nagwag.Bench.Cli.Tests.Photos.Keeping.Finding;

/// <summary>
/// "Show me all photos of the one with the blue shirt": what opens on the person's screen, what the chat's AI hears of
/// it, and that no picture, path or outside file ever comes along.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0016-camera-captures-are-returned-by-reference.md">decision record 0016: camera captures are returned by reference</seealso>
[FixtureLifeCycle(LifeCycle.InstancePerTestCase)]
public sealed class KeptPicturesTests : IDisposable
{
    private readonly WrittenEvents _written = new();
    private readonly string _data = Directory.CreateTempSubdirectory("kept-pictures-").FullName;
    private readonly PretendViewer _viewer = new();
    private readonly PhotoFolder _photos;
    private readonly KeptPhotoTools _tools;

    /// <summary>A chat with a screen of its own, over the planted events.</summary>
    public KeptPicturesTests()
    {
        _photos = PhotoFolder.Open(_data, leavesItsPhotos: false, TimeProvider.System);
        var screen = new ViewerPhotoScreen(_photos, _viewer, () => TextWriter.Null);
        _tools = new KeptPhotoTools(() => _written.Pictures, new PhotoOpener(screen), () => null);
    }

    /// <inheritdoc />
    public void Dispose()
    {
        _photos.Dispose();
        Directory.Delete(_data, recursive: true);
        _written.Dispose();
    }

    /// <summary>One photo that fits opens as itself, and who can't be found is said.</summary>
    [Test]
    public async Task TheBlueShirt_OpensAsOnePhoto_AndWhatIsMissingIsSaid()
    {
        await _written.WriteAsync();

        var told = await _tools.ShowKeptPhotos(["navy top", "blue shirt"], day: "2026-12-31");

        Assert.That(told, Does.Contain("2026-12-31 20:15:04, event 2026-12-31 20-15-03, photo 1: man, blue shirt")
            .And.Contain("can't be found by words: 1.").And.Contain("lost: 2 or more.").And.Not.Contain("photo 2"));
        Assert.That(_viewer.Given.Single().Path, Does.EndWith(".jpg"));
    }

    /// <summary>Another everyday word for the same garment opens the photo at once, with no question first.</summary>
    [TestCase("man in the blue top")]
    [TestCase("blue T-shirt")]
    public async Task AnotherWordForIt_OpensThePhotoToo(string words)
    {
        _written.PlantPhotos("21-00-00", [1], WrittenEvents.Wearing("blue", "shirt"));

        var told = await _tools.ShowKeptPhotos([words]);

        Assert.That(told, Does.Contain("event 2026-12-31 21-00-00, photo 1: man, blue shirt"));
        Assert.That(_viewer.Given, Has.Count.EqualTo(1));
    }

    /// <summary>Photos of several events open on one page, in order of time, each under what the list says.</summary>
    [Test]
    public async Task SeveralPhotos_OpenOnOnePage_InOrderOfTime()
    {
        _written.PlantPhotos("22-00-00", [1], WrittenEvents.Wearing("blue", "shirt"));
        _written.PlantPhotos("21-00-00", [1, 2, 3, 20], WrittenEvents.Wearing("blue", "shirt"));

        var told = await _tools.ShowKeptPhotos(["blue shirt"]);

        var page = Page();
        string[] titles = [.. page.Split("<figcaption>").Skip(1).Select(part => part.Split('<')[0])];
        Assert.That(titles, Is.EqualTo(new[]
        {
            "2026-12-31 21:00:01, event 2026-12-31 21-00-00, photo 1",
            "2026-12-31 21:00:02, event 2026-12-31 21-00-00, photo 2",
            "2026-12-31 21:00:03, event 2026-12-31 21-00-00, photo 3",
            "2026-12-31 21:00:20, event 2026-12-31 21-00-00, photo 4",
            "2026-12-31 22:00:01, event 2026-12-31 22-00-00, photo 1"
        }));
        Assert.That(titles, Has.All.Matches<string>(title => told.Contains($"{title}: man, blue shirt")));
        Assert.That(told, Does.Not.Contain("weren't opened"));
    }

    /// <summary>
    /// Twelve are all shown, even those of one second. Of more, the first and the last of the moment are among them.
    /// </summary>
    [TestCase(12, 0)]
    [TestCase(13, 1)]
    [TestCase(20, 8)]
    public void UpToTwelve_AllAreShown(int fitting, int more)
    {
        _written.PlantPhotos("21-00-00", [.. Enumerable.Range(0, fitting)], WrittenEvents.Wearing("blue", "shirt"));

        var found = Find(["blue shirt"]);

        Assert.That((found.Photos.Count, found.More, found.MoreMoments), Is.EqualTo((12, more, 0)));
        Assert.That((found.Photos[0].Number, found.Photos[^1].Number), Is.EqualTo((1, fitting)));
    }

    /// <summary>A long visit gives twelve photos at most, of its newest moments, and the rest is counted.</summary>
    [Test]
    public void ManyMoments_GiveTheNewestTwelve_AndTheRestIsCounted()
    {
        _written.PlantPhotos("21-00-00", [.. Enumerable.Range(0, 80).Select(at => at * 10)],
            WrittenEvents.Wearing("blue", "shirt"));

        var found = Find(["blue shirt"]);

        Assert.That((found.Photos.Count, found.More, found.MoreMoments), Is.EqualTo((12, 68, 15)));
        Assert.That(found.Photos[^1].At, Is.EqualTo("2026-12-31 21:13:00"));
    }

    /// <summary>
    /// A time alone is its own minute, the photo nearest to it first. Words that fit there leave only theirs, and with
    /// words that fit none the nearest twelve open.
    /// </summary>
    [TestCase("red coat", 1, "21:00:36")]
    [TestCase("", 12, "21:00:36 21:00:37 21:00:35")]
    [TestCase("the person that came past the white wall", 12, "21:00:36 21:00:37 21:00:35")]
    public async Task ATimeAlone_IsItsMinute_TheNearestFirst(string words, int photos, string nearest)
    {
        KeptPerson[] blue = [WrittenEvents.Wearing("blue", "shirt")];
        KeptPerson[] red = [WrittenEvents.Wearing("red", "coat")];
        _written.PlantVisit("21-00-00", [.. Enumerable.Range(0, 90).Select(at => (at, at is 36 or 70 ? red : blue))]);

        var told = await _tools.ShowKeptPhotos([words], from: "21:00:36");

        string[] times = [.. told.Split("2026-12-31 ").Skip(1).Where(part => part[2] == ':').Select(part => part[..8])];
        Assert.That(string.Join(' ', times.Take(3)), Is.EqualTo(nearest));
        Assert.That(times, Has.Length.EqualTo(photos));
        Assert.That(_viewer.Given, Has.Count.EqualTo(1));
    }

    /// <summary>The words have to be one person's, and somebody who may be an animal is left out when asked.</summary>
    [TestCase("blue coat", false, 0)]
    [TestCase("red coat", false, 1)]
    [TestCase("red coat", true, 0)]
    [TestCase("blue shirt", true, 1)]
    public void TheWords_AreOfOnePerson(string words, bool onlySure, int photos)
    {
        _written.PlantPhotos("21-00-00", [1], WrittenEvents.Wearing("blue", "shirt"),
            WrittenEvents.Wearing("red", "coat", mayBeAnimal: true));

        Assert.That(Find([words], onlySure).Photos, Has.Count.EqualTo(photos));
    }

    /// <summary>The strip under a photo is known again, so nobody takes its rows for the photo's.</summary>
    [Test]
    public async Task TheStrip_IsKeptWithThePhoto()
    {
        var strip = new StripReply(StripOutcome.PutOn, 40, 720);
        await using (var kept = _written.Open())
            await kept.KeepAsync(new PhotoEvent(new DateTimeOffset(2026, 12, 31, 18, 15, 3, TimeSpan.Zero),
                NoticingSensors.Radar), WrittenEvents.Photo(1) with { Strip = strip });

        Assert.That(Find([]).Photos.Single().Photo.Strip, Is.EqualTo(strip));
    }

    /// <summary>The AI hears no picture, no path and no file, and what was read stands in the frame.</summary>
    [Test]
    public async Task TheAnswer_HasNoPictureNoPathAndNoFile()
    {
        await _written.WriteAsync();
        _written.PlantPhotos("21-00-00", [1], WrittenEvents.Wearing("blue", "shirt"));

        string[] given =
        [
            await _tools.ShowKeptPhotos(["blue shirt"]),
            await _tools.ShowKeptPhotos(eventName: WrittenEvents.Name, number: 1),
            await _tools.ShowKeptPhotos(["green coat"]), await _tools.ShowKeptPhotos(eventName: "..", number: 1)
        ];

        foreach (var secret in new[]
                 {
                     WrittenEvents.PhotoBytes, Convert.ToBase64String(WrittenEvents.Photo(1).Jpeg.Span), ".jpg",
                     ".html", "what-it-saw", _written.Root, _data, "bench-photos"
                 })
            Assert.That(given, Has.None.Contains(secret));
        foreach (var answer in given.Take(2))
            Assert.That(answer.IndexOf("man, blue shirt", StringComparison.Ordinal),
                Is.GreaterThan(answer.IndexOf("<outside-text kind=\"tool-result\"", StringComparison.Ordinal))
                    .And.LessThan(answer.IndexOf("</outside-text", StringComparison.Ordinal)));
    }

    /// <summary>The page has the photos in it, loads nothing from anywhere and goes when the chat ends.</summary>
    [Test]
    public async Task ThePage_LoadsNothing_AndGoesWithTheChat()
    {
        _written.PlantPhotos("21-00-00", [1, 40], WrittenEvents.Wearing("<script>", "shirt"));

        await _tools.ShowKeptPhotos();

        var (page, path) = (Page(), _viewer.Given.Single().Path);
        Assert.That(page, Does.Contain("default-src 'none'; img-src data:").And.Not.Contain("<script")
            .And.Not.Contain("http://").And.Not.Contain("https://").And.Not.Contain("shirt"));
        Assert.That(page.Split("src=\"").Skip(1), Has.Exactly(2).StartsWith("data:image/jpeg;base64,"));
        Assert.That(PhotoName.IsOurs(Path.GetFileName(path)), Is.True);
        _photos.Dispose();
        Assert.That(File.Exists(path), Is.False);
    }

    /// <summary>Only a photo's own file in its own event is read, whatever the index calls it.</summary>
    [Test]
    public void AFileElsewhere_IsNeverRead_AndAMissingOneIsCounted()
    {
        _written.PlantPhotos("21-00-00", [1, 100, 200], WrittenEvents.Wearing("blue", "shirt"));
        File.WriteAllText(Path.Combine(_written.Root, "x.jpg"), "ELSEWHERE");
        var folder = Path.Combine(_written.Root, "2026-12-31", "21-00-00");
        File.Delete(Path.Combine(folder, "photo-2.jpg"));
        using (var large = File.OpenWrite(Path.Combine(folder, "photo-3.jpg"))) large.SetLength(9 * 1024 * 1024);

        var found = Find([]);

        Assert.That(found.Photos.Single().Photo.Jpeg.ToArray(), Is.EqualTo(WrittenEvents.Photo(1).Jpeg.ToArray()));
        Assert.That(found.Unreadable, Is.EqualTo(2));
    }

    /// <summary>
    /// An event of before, with its files together, and one of now are found side by side, each photo once. A copy with
    /// boxes or a strip is no photo.
    /// </summary>
    [Test]
    public async Task AnEventOfBeforeAndOneOfNow_AreFoundTogether()
    {
        _written.PlantPhotos("19-00-00", [1], WrittenEvents.Wearing("blue", "shirt"));
        await _written.WriteAsync();
        foreach (var other in new[] { "with-boxes/photo-1.jpg", "strips/strip-1.jpg" })
            await File.WriteAllTextAsync(Path.Combine(_written.Folder, other), "NO-PHOTO");

        var found = Find([]).Photos;

        Assert.That(found.Select(one => (one.Event, one.Number)), Is.EqualTo(new[]
        {
            ("2026-12-31 19-00-00", 1), (WrittenEvents.Name, 1), (WrittenEvents.Name, 2)
        }));
        Assert.That(found.Select(one => one.Photo.Jpeg.ToArray()),
            Is.All.EqualTo(WrittenEvents.Photo(1).Jpeg.ToArray()));
    }

    /// <summary>
    /// Once an empty photo is put away, all photos are those that stayed, each under its old number, and none is told
    /// to be unreadable.
    /// </summary>
    [Test]
    public async Task APhotoPutAway_IsLeftOut_AndNotCalledUnreadable()
    {
        await _written.WriteAsync();
        var kept = KeptEvent.Read(_written.Agents)!;
        var away = kept.Photos[0] with { PutAwayAt = kept.StartedAt.AddMinutes(2) };
        (kept with { Photos = [away, kept.Photos[1]] }).Write(_written.Agents, isFirst: false);
        File.Delete(Path.Combine(_written.Folder, "photos", "photo-1.jpg"));

        var found = Find([]);

        Assert.That((found.Photos.Single().Number, found.Unreadable, found.NotRead), Is.EqualTo((2, 0, 0)));
    }

    /// <summary>A photo's file or an event's folder that is only a link to elsewhere isn't followed.</summary>
    [TestCase(true)]
    [TestCase(false)]
    public void ALink_IsNotFollowed(bool isFolder)
    {
        _written.PlantPhotos("21-00-00", [1], WrittenEvents.Wearing("blue", "shirt"));
        var folder = Path.Combine(_written.Root, "2026-12-31", "21-00-00");
        var (link, elsewhere) = (isFolder ? folder : Path.Combine(folder, "photo-1.jpg"), Path.Combine(_data, "away"));
        Directory.Move(link, elsewhere);
        if (isFolder) Nagwag.Testing.FolderLink.Make(link, elsewhere);
        else MakeFileLink(link, elsewhere);

        Assert.That(Find([]).Photos, Is.Empty);
    }

    /// <summary>No name leads anywhere but to an event that is there.</summary>
    [TestCase("..")]
    [TestCase("2026-12-31/20-15-03")]
    [TestCase("2026-12-31 ../../outside")]
    [TestCase("outside 20-15-03")]
    [TestCase("C:\\Windows")]
    public async Task AnotherName_FindsNothing(string name)
    {
        await _written.WriteAsync();
        _written.Plant("../outside", "20-15-03", "{}");

        var found = _written.Pictures.Find(PhotoSearch.ForOne(name, 1), CancellationToken.None);

        Assert.That((found.How, found.Photos.Count), Is.EqualTo((EventLookUp.NoSuchEvent, 0)));
    }

    /// <summary>Finding and opening writes, removes and changes nothing among the events.</summary>
    [Test]
    public async Task Opening_ChangesNoEvent()
    {
        await _written.WriteAsync();
        var before = ListFiles();

        await _tools.ShowKeptPhotos();
        await _tools.ShowKeptPhotos(eventName: WrittenEvents.Name, number: 2);

        Assert.That(_viewer.Given, Is.Not.Empty);
        Assert.That(ListFiles(), Is.EqualTo(before));
    }

    private FoundPhotos Find(string[] words, bool onlySure = false)
    {
        EventSearch.TryParse(("", "", ""), words, PeopleWanted.Any, default, out var what);
        return _written.Pictures.Find(new PhotoSearch(what, onlySure), CancellationToken.None);
    }

    private string Page() => System.Text.Encoding.UTF8.GetString(_viewer.Given.Single().Jpeg);

    private static void MakeFileLink(string link, string target)
    {
        try
        {
            File.CreateSymbolicLink(link, target);
        }
        catch (IOException refused)
        {
            Assert.Ignore($"This computer lets nobody make a link to a file here: {refused.GetType().Name}.");
        }
    }

    private string[] ListFiles() =>
    [
        .. new DirectoryInfo(_written.Root).EnumerateFiles("*", SearchOption.AllDirectories)
            .Select(file => $"{file.FullName} {file.LastWriteTimeUtc:O} {file.Length}").Order()
    ];
}

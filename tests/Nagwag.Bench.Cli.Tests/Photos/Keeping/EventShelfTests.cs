using System.Runtime.Versioning;
using System.Security.AccessControl;
using System.Security.Principal;
using Nagwag.Bench.Cli.Photos.Keeping;
using Nagwag.Bench.Cli.Photos.Keeping.Index;
using Nagwag.Bench.Cli.Photos.Keeping.Saving;
using Nagwag.Packs.Watch.Noticing;
using Nagwag.Testing;

namespace Nagwag.Bench.Cli.Tests.Photos.Keeping;

/// <summary>
/// What is cleared away: whole events, the oldest first, never the one being written, and never anything the program
/// didn't put there.
/// </summary>
[FixtureLifeCycle(LifeCycle.InstancePerTestCase)]
public sealed class EventShelfTests : IDisposable
{
    /// <summary>What one planted photo takes.</summary>
    private const int OnePhoto = 100_000;

    private static readonly DateTimeOffset Now = new(2026, 12, 31, 18, 0, 0, TimeSpan.Zero);

    private readonly string _root = Directory.CreateTempSubdirectory("event-shelf-").FullName;

    /// <summary>The folder goes, with whatever a test left in it.</summary>
    public void Dispose() => Directory.Delete(_root, recursive: true);

    /// <summary>An event past its days goes whole, and its day with it once that is empty.</summary>
    [Test]
    public void AnEventPastItsDays_Goes_AndItsEmptyDayToo()
    {
        Plant("2026-12-23", "08-00-00");
        foreach (var scene in new[] { "scene.json", "scene-for-model.svg", "scene.svg", "scene.svg.saving" })
            Write($"2026-12-23/08-00-00/{scene}", "ours");
        Plant("2026-12-24", "19-59-59");
        Plant("2026-12-24", "20-00-01");

        Shelf().Clean(open: null);

        Assert.That(Events(), Is.EqualTo(new[] { "2026-12-24/20-00-01" }));
        Assert.That(Directory.Exists(Path.Combine(_root, "2026-12-23")), Is.False);
    }

    /// <summary>
    /// An event with its files in folders goes whole too, with what was half written, and counts all of it in the room.
    /// What a person put in one of those folders stays, and a folder that only leads elsewhere is left alone.
    /// </summary>
    [Test]
    public void AnEventWithFolders_GoesWhole_ButForWhatIsTheirs()
    {
        var gone = PlantNew("2026-12-01", "08-00-00");
        PlantNew("2026-12-01", "09-00-00");
        Write("2026-12-01/09-00-00/photos/photo-01.jpg", "mine");
        Write("2026-12-01/09-00-00/notes.txt", "mine");
        var linked = PlantNew("2026-12-01", "10-00-00");
        var elsewhere = Path.Combine(_root, "elsewhere");
        Directory.Move(Path.Combine(linked, "photos"), elsewhere);
        FolderLink.Make(Path.Combine(linked, "photos"), elsewhere);

        Assert.That(Shelf(room: 2 * OnePhoto).TryMakeRoom(1, open: null), Is.True);

        Assert.That(Directory.Exists(gone), Is.False);
        Assert.That(FilesLeft().Where(path => path.Contains("09-00-00", StringComparison.Ordinal)),
            Is.EqualTo(new[] { "2026-12-01/09-00-00/notes.txt", "2026-12-01/09-00-00/photos/photo-01.jpg" }));
        Assert.That(File.Exists(Path.Combine(elsewhere, "photo-1.jpg")), Is.True);
    }

    /// <summary>When the room is too small the oldest go, as few as make it fit.</summary>
    [Test]
    public void WhenTheRoomIsTooSmall_TheOldestGoFirst()
    {
        Plant("2026-12-31", "10-00-00-10");
        Plant("2026-12-31", "10-00-00-2");
        Plant("2026-12-30", "23-00-00");
        Plant("2026-12-31", "11-00-00");

        var hasRoom = Shelf(room: 3 * OnePhoto).TryMakeRoom(OnePhoto / 2, open: null);

        Assert.That(hasRoom, Is.True);
        Assert.That(Events(), Is.EqualTo(new[] { "2026-12-31/10-00-00-10", "2026-12-31/11-00-00" }));
    }

    /// <summary>
    /// When the room is too small the copies with boxes and then the strips go, of the oldest event first and as few
    /// as make it fit. An event goes with its photo only once no copy is left.
    /// </summary>
    [TestCase(5.6, "1: strips photos, 2: with-boxes strips photos, 3: with-boxes strips photos")]
    [TestCase(5.2, "1: photos, 2: with-boxes strips photos, 3: with-boxes strips photos")]
    [TestCase(3.2, "1: photos, 2: photos, 3: photos")]
    [TestCase(2.2, "2: photos, 3: photos")]
    public void WhenTheRoomIsTooSmall_TheCopiesGoBeforeAnyPhoto(double photosOfRoom, string left)
    {
        string[] times = ["10-00-01", "10-00-02", "10-00-03"];
        foreach (var time in times) PlantNew("2026-12-31", time, copy: OnePhoto / 2);

        var room = (long)(photosOfRoom * OnePhoto);
        Assert.That(Shelf(room).Clean(open: null), Is.LessThanOrEqualTo(room).And.EqualTo(Shelf().Clean(open: null)));

        Assert.That(string.Join(", ", times.Select(Tell).OfType<string>()), Is.EqualTo(left));

        string? Tell(string time)
        {
            string[] folders = ["with-boxes", "strips", "photos"];
            var kept = folders.Where(folder =>
                FilesLeft().Any(path => path.Contains($"{time}/{folder}/", StringComparison.Ordinal))).ToList();
            return kept.Count > 0 ? $"{time[^1]}: {string.Join(' ', kept)}" : null;
        }
    }

    /// <summary>
    /// The copies of the event being written stay, and so do a file the person put among the copies and the whole of
    /// an event of before, while the copies of a newer event make the room.
    /// </summary>
    [Test]
    public void WhatIsNoCopyOfAnEventThatIsOver_Stays()
    {
        Plant("2026-12-30", "08-00-00");
        var open = PlantNew("2026-12-30", "09-00-00", copy: OnePhoto);
        PlantNew("2026-12-30", "10-00-00", copy: OnePhoto);
        Write("2026-12-30/10-00-00/with-boxes/holiday.jpg", "mine");
        Write("2026-12-30/10-00-00/with-boxes/photo-2.jpg", "mine");
        var before = FilesLeft();

        Shelf(room: 11 * OnePhoto / 2).Clean(open);

        Assert.That(before.Except(FilesLeft()), Is.EquivalentTo(new[]
        {
            "2026-12-30/10-00-00/with-boxes/photo-1.jpg", "2026-12-30/10-00-00/strips/strip-1.jpg"
        }));
    }

    /// <summary>The event being written stays, however old it is and however little room there is.</summary>
    [Test]
    public void TheOpenEvent_Stays()
    {
        var open = Plant("2026-12-01", "10-00-00");
        Plant("2026-12-31", "11-00-00");

        var hasRoom = Shelf(room: OnePhoto).TryMakeRoom(OnePhoto, open);

        Assert.That((hasRoom, string.Join(",", Events())), Is.EqualTo((false, "2026-12-01/10-00-00")));
    }

    /// <summary>
    /// The person may keep their own things in the folder. What isn't ours stays, in a folder named as ours are, in one
    /// with an index that isn't ours, and beside our own photos.
    /// </summary>
    [Test]
    public void WhatTheProgramDidntPutThere_Stays()
    {
        string[] theirs =
        [
            "holiday/photo-1.jpg", "2020-01-01/photo-1.jpg", "2020-01-01/08-00-00/photo-1.jpg",
            "2020-01-01/beach/what-it-saw.json", "2020-01-02/08-00-00/what-it-saw.json",
            "2020-01-02/08-00-00/holiday.jpg", "2020-01-03/08-00-00/notes.txt", "2020-01-03/08-00-00/photo-2.jpg"
        ];
        Plant("2020-01-03", "08-00-00");
        foreach (var path in theirs) Write(path, "mine");

        Shelf(room: 1).Clean(open: null);

        Assert.That(FilesLeft(), Is.EquivalentTo(theirs));
    }

    /// <summary>An index somebody changed can't have a file deleted that isn't a photo of its own folder.</summary>
    [Test]
    public void AnIndexThatNamesAnotherFile_DeletesNoOther()
    {
        Write("precious.txt", "mine");
        Plant("2020-01-01", "08-00-00", named: "../../precious.txt");

        Shelf().Clean(open: null);

        Assert.That(FilesLeft(), Is.EqualTo(new[] { "precious.txt" }));
    }

    /// <summary>A large file of the person's own beside our photos takes no room, so it costs no event.</summary>
    [Test]
    public void AFileOfTheirs_TakesNoRoom()
    {
        Plant("2026-12-30", "10-00-00");
        var newest = Plant("2026-12-31", "11-00-00");
        File.WriteAllBytes(Path.Combine(newest, "film.mp4"), new byte[50 * OnePhoto]);

        var hasRoom = Shelf(room: 4 * OnePhoto).TryMakeRoom(OnePhoto, open: null);

        Assert.That((hasRoom, Events().Length), Is.EqualTo((true, 2)));
    }

    /// <summary>
    /// An event whose index was damaged loses its photos and scenes once it is past its days, and nothing else in it.
    /// Before that it stays, also when there is no room.
    /// </summary>
    [TestCase("")]
    [TestCase("{\"startedAt\":")]
    [TestCase("\0\0\0\0")]
    public void ADamagedEvent_LosesItsPhotos_OnceItIsTooOld(string index)
    {
        foreach (var day in new[] { "2026-12-20", "2026-12-31" })
        {
            Plant(day, "08-00-00");
            Write($"{day}/08-00-00/what-it-saw.json", index);
            Write($"{day}/08-00-00/photo-2.jpg.saving", "half");
            Write($"{day}/08-00-00/photo-01.jpg", "mine");
            Write($"{day}/08-00-00/scene.json", "ours");
        }

        Shelf(room: 1).Clean(open: null, wanted: OnePhoto);

        Assert.That(FilesLeft(), Is.EqualTo(new[]
        {
            "2026-12-20/08-00-00/photo-01.jpg", "2026-12-20/08-00-00/what-it-saw.json",
            "2026-12-31/08-00-00/photo-01.jpg", "2026-12-31/08-00-00/photo-1.jpg",
            "2026-12-31/08-00-00/photo-2.jpg.saving", "2026-12-31/08-00-00/scene.json",
            "2026-12-31/08-00-00/what-it-saw.json"
        }));
    }

    /// <summary>A day and an event that can't be looked into hold up nothing: the old ones beside them go.</summary>
    [Test]
    [Platform("Win")]
    [SupportedOSPlatform("windows")]
    public void WhatCantBeLookedInto_StopsNoCleaning()
    {
        Plant("2026-12-01", "08-00-00");
        Plant("2026-12-02", "08-00-00");
        var locked = Plant("2026-12-03", "08-00-00");
        Plant("2026-12-03", "09-00-00");
        var closed = new DirectoryInfo(Path.Combine(_root, "2026-12-01"));
        var nobody = new FileSystemAccessRule(WindowsIdentity.GetCurrent().User!, FileSystemRights.ListDirectory,
            AccessControlType.Deny);
        var rights = closed.GetAccessControl();
        rights.AddAccessRule(nobody);
        closed.SetAccessControl(rights);
        try
        {
            Assert.Throws<UnauthorizedAccessException>(() => closed.GetDirectories(), "it can't be looked into");
            using var index = File.Open(Path.Combine(locked, "what-it-saw.json"), FileMode.Open, FileAccess.Read,
                FileShare.None);

            Shelf().Clean(open: null);
        }
        finally
        {
            rights.RemoveAccessRule(nobody);
            closed.SetAccessControl(rights);
        }

        Assert.That(Events(), Is.EqualTo(new[] { "2026-12-01/08-00-00", "2026-12-03/08-00-00" }));
        Assert.That(FilesLeft(), Has.Length.EqualTo(4), "a locked index isn't a damaged one, so its photo stays");
    }

    /// <summary>A link in the folder is never followed, wherever it leads.</summary>
    [Test]
    public void ALink_IsNotFollowed()
    {
        var elsewhere = Directory.CreateTempSubdirectory("event-shelf-elsewhere-").FullName;
        try
        {
            Plant("2020-01-01", "08-00-00", under: elsewhere);
            FolderLink.Make(Path.Combine(_root, "2020-01-01"), Path.Combine(elsewhere, "2020-01-01"));

            Shelf().Clean(open: null);

            Assert.That(Directory.GetFiles(elsewhere, "*", SearchOption.AllDirectories), Has.Length.EqualTo(2));
        }
        finally
        {
            Directory.Delete(elsewhere, recursive: true);
        }
    }

    /// <summary>An event with a photo somebody has open stays known as ours, and goes at a later time.</summary>
    [Test]
    [Platform("Win")]
    public void AnEventSomebodyLooksAt_GoesLater()
    {
        var path = Plant("2020-01-01", "08-00-00");
        using (File.Open(Path.Combine(path, "photo-1.jpg"), FileMode.Open, FileAccess.Read, FileShare.Read))
            Shelf().Clean(open: null);
        Assert.That(Events(), Has.Length.EqualTo(1));

        Shelf().Clean(open: null);

        Assert.That(Events(), Is.Empty);
    }

    /// <summary>
    /// A photo put away as empty goes a day later, and its folders with the last one. The event it came from, older
    /// than that, and what a person put beside it stay.
    /// </summary>
    [Test]
    public void AnEmptyPhoto_GoesADayAfterItWasPutAway()
    {
        Plant("2026-12-29", "08-00-00");
        PlantEmpty("2026-12-29/08-00-00/photo-2.jpg", hoursAgo: 25);
        PlantEmpty("2026-12-29/08-00-00/strip-2.jpg", hoursAgo: 25);
        PlantEmpty("2026-12-30/21-00-00/photo-1.jpg", hoursAgo: 23);
        PlantEmpty("2026-12-30/21-00-00/mine.jpg", hoursAgo: 99);

        Shelf().Clean(open: null);

        Assert.That(FilesLeft(), Is.EqualTo(new[]
        {
            "2026-12-29/08-00-00/photo-1.jpg", "2026-12-29/08-00-00/what-it-saw.json",
            "empty-photos/2026-12-30/21-00-00/mine.jpg", "empty-photos/2026-12-30/21-00-00/photo-1.jpg"
        }));
        Assert.That(Directory.Exists(Path.Combine(_root, "empty-photos", "2026-12-29")), Is.False);
    }

    /// <summary>
    /// Empty photos count in the room, and go before any event does, the one put away longest ago first.
    /// </summary>
    [Test]
    public void WhenTheRoomIsTooSmall_EmptyPhotosGoBeforeAnyEvent()
    {
        Plant("2026-12-30", "08-00-00");
        PlantEmpty("2026-12-31/10-00-00/photo-1.jpg", hoursAgo: 1);
        PlantEmpty("2026-12-31/10-00-00/photo-2.jpg", hoursAgo: 2);

        var hasRoom = Shelf(room: 3 * OnePhoto).TryMakeRoom(OnePhoto / 2, open: null);

        Assert.That((hasRoom, Events().Length), Is.EqualTo((true, 1)));
        Assert.That(FilesLeft().Where(file => file.StartsWith("empty", StringComparison.Ordinal)),
            Is.EqualTo(new[] { "empty-photos/2026-12-31/10-00-00/photo-1.jpg" }));
    }

    /// <summary>An empty photo goes before the strip of an event, and the strip before the event's own photo.</summary>
    [TestCase(3.4, 0, 2)]
    [TestCase(2.4, 0, 1)]
    [TestCase(1.4, 0, 0)]
    public void AnEmptyPhoto_GoesBeforeACopy(double photosOfRoom, int empties, int copies)
    {
        PlantNew("2026-12-30", "08-00-00", copy: OnePhoto);
        PlantEmpty("2026-12-31/10-00-00/photo-1.jpg", hoursAgo: 1);

        Shelf(room: (long)(photosOfRoom * OnePhoto)).Clean(open: null);

        Assert.That((Count("empty-photos/"), Count("/with-boxes/") + Count("/strips/strip-1.jpg")),
            Is.EqualTo((empties, copies)));
        Assert.That(Count("/photos/"), Is.EqualTo(1), "the event's own photo stays");

        int Count(string part) => FilesLeft().Count(path => path.Contains(part, StringComparison.Ordinal));
    }

    /// <summary>A file among the empty photos, put away so long ago.</summary>
    private void PlantEmpty(string path, int hoursAgo)
    {
        var file = Path.Combine(_root, "empty-photos", path);
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        File.WriteAllBytes(file, new byte[OnePhoto]);
        File.SetLastWriteTimeUtc(file, Now.UtcDateTime.AddHours(-hoursAgo));
    }

    private EventShelf Shelf(long room = 100 * OnePhoto) =>
        new(_root, TimeSpan.FromDays(7), room, new TwoHoursAhead(Now));

    /// <summary>An event of ours with one photo, by its folders.</summary>
    private string Plant(string day, string time, string named = "photo-1.jpg", string? under = null)
    {
        var path = Path.Combine(under ?? _root, day, time);
        Directory.CreateDirectory(path);
        new KeptEvent(Now, NoticingSensors.Radar, "looker", "manager", [new KeptPhoto(named, Now, false, [])])
            .Write(path, isFirst: true);
        File.WriteAllBytes(Path.Combine(path, "photo-1.jpg"), new byte[OnePhoto]);
        return path;
    }

    /// <summary>
    /// The same as the program writes it now, with one of every file it gives a name to, its copy with boxes and its
    /// strip of this many bytes.
    /// </summary>
    private string PlantNew(string day, string time, int copy = 4)
    {
        var paths = EventPaths.OfNew(Path.Combine(_root, day, time));
        foreach (var folder in paths.Folders) Directory.CreateDirectory(folder);
        new KeptEvent(Now, NoticingSensors.Radar, "looker", "manager", [new KeptPhoto("photo-1.jpg", Now, false, [])])
            .Write(paths.Agents, isFirst: true);
        File.WriteAllBytes(paths.Photo(1), new byte[OnePhoto]);
        foreach (var file in new[] { paths.WithBoxes(1), paths.Strip(1) }) File.WriteAllBytes(file, new byte[copy]);
        string[] others = [paths.Story, paths.ScenePicture, paths.Scenes, paths.SceneForModel];
        foreach (var file in others.Append(paths.SavingOf(paths.Strip(1)))) File.WriteAllText(file, "ours");
        return paths.Folder;
    }

    private void Write(string path, string text)
    {
        var whole = Path.Combine(_root, path);
        Directory.CreateDirectory(Path.GetDirectoryName(whole)!);
        File.WriteAllText(whole, text);
    }

    private string[] Events() =>
    [
        .. FilesLeft().Where(path => path.EndsWith("/what-it-saw.json", StringComparison.Ordinal))
            .Select(path => path[..path.LastIndexOf('/')])
    ];

    private string[] FilesLeft() =>
    [
        .. Directory.GetFiles(_root, "*", SearchOption.AllDirectories)
            .Select(path => Path.GetRelativePath(_root, path).Replace('\\', '/')).Order(StringComparer.Ordinal)
    ];
}

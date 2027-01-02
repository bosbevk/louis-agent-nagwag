using Nagwag.Bench.Cli.Photos.Keeping;
using Nagwag.Bench.Cli.Photos.Keeping.Index;
using Nagwag.Packs.Watch.Movements.Keeping;
using Nagwag.Packs.Watch.Noticing;
using Nagwag.Packs.Watch.Photos;
using Nagwag.Storage.Failures;

namespace Nagwag.Bench.Cli.Tests.Photos.Keeping;

/// <summary>One event's folder on a disk that refuses something: it leaves nothing half done behind.</summary>
[FixtureLifeCycle(LifeCycle.InstancePerTestCase)]
public sealed class EventFolderTests : IDisposable
{
    private static readonly DateTimeOffset Began = new(2026, 12, 31, 18, 15, 3, TimeSpan.Zero);
    private static readonly PhotoEvent During = new(Began, NoticingSensors.Radar);

    private readonly string _root = Directory.CreateTempSubdirectory("event-folder-").FullName;

    /// <summary>The folder goes, with whatever a test left in it.</summary>
    public void Dispose() => Directory.Delete(_root, recursive: true);

    /// <summary>
    /// On a disk that keeps no rights no empty folder stays, whether or not it was made before the refusal, and the
    /// refusal itself is what comes through.
    /// </summary>
    [Test]
    public void ADiskThatKeepsNoRights_GetsNoEmptyFolders([Values] bool isMadeFirst, [Values] bool isTheirDay)
    {
        var day = Path.Combine(_root, "2026-12-31");
        if (isTheirDay) Directory.CreateDirectory(day);

        Assert.Throws<FolderNotPrivateException>(() => Create(path =>
        {
            if (isMadeFirst) Directory.CreateDirectory(path);
            throw new FolderNotPrivateException(path);
        }));

        Assert.That(Directory.GetFileSystemEntries(_root), Is.EqualTo(isTheirDay ? [day] : Array.Empty<string>()));
    }

    /// <summary>
    /// A photo that can't get its name, because a file that isn't ours has it, leaves that file, no half photo and an
    /// index without it.
    /// </summary>
    [Test]
    public void APhotoThatCantBeSaved_LeavesNothing_AndTakesNoFilesPlace()
    {
        var folder = Create();
        var theirs = Path.Combine(folder.Path, "photos", "photo-1.jpg");
        File.WriteAllText(theirs, "mine");

        Assert.Throws<IOException>(() => folder.Add(Photo(1), During));

        Assert.Multiple(() =>
        {
            Assert.That(File.ReadAllText(theirs), Is.EqualTo("mine"));
            Assert.That(FilesIn(folder), Is.EqualTo(new[] { "agents/what-it-saw.json", "photos/photo-1.jpg" }),
                "the story takes no room before the photo has it");
            Assert.That(KeptEvent.Read(Path.Combine(folder.Path, "agents"))!.Photos, Is.Empty);
        });
    }

    /// <summary>
    /// At the top of an event lie only its story and its drawing, beside four folders, and the story grows with each
    /// line the person reads.
    /// </summary>
    [Test]
    public void EachFile_LiesInItsPlace()
    {
        var folder = Create();
        folder.Add(Photo(1), During);
        folder.KeepScene(new PhotoScene(1, Began, false, "{}", "text", "model", "person"));
        var before = File.ReadAllText(Path.Combine(folder.Path, "story.txt"));
        folder.NoteTold(new KeptLine(Began.AddSeconds(2), "A man is at the gate.", null, null), capture: 1);

        Assert.Multiple(() =>
        {
            Assert.That(FilesIn(folder), Is.EqualTo(new[]
            {
                "agents/scene-for-model.svg", "agents/scene.json", "agents/what-it-saw.json", "photos/photo-1.jpg",
                "scene.svg", "story.txt"
            }));
            Assert.That(Directory.GetDirectories(folder.Path).Select(Path.GetFileName),
                Is.EquivalentTo(new[] { "with-boxes", "strips", "photos", "agents" }));
            Assert.That(before, Does.StartWith("20:15:03. The radar noticed something."));
            Assert.That(File.ReadAllText(Path.Combine(folder.Path, "story.txt")),
                Is.EqualTo($"20:15:05  A man is at the gate.{Environment.NewLine}"));
        });
    }

    /// <summary>A story that can't be written costs no photo, and is written with a later one.</summary>
    [Test]
    public void AStoryThatCantBeWritten_CostsNoPhoto()
    {
        var folder = Create();
        var story = Path.Combine(folder.Path, "story.txt");
        // No file can take the place of a folder.
        Directory.CreateDirectory(story);
        folder.Add(Photo(1), During);
        folder.NoteTold(new KeptLine(Began, "A man is at the gate.", null, null), capture: 1);
        Directory.Delete(story);
        folder.Add(Photo(2), During);

        Assert.That(FilesIn(folder), Does.Contain("photos/photo-1.jpg").And.Contain("photos/photo-2.jpg"));
        Assert.That(File.ReadAllText(story), Does.Contain("A man is at the gate."));
    }

    /// <summary>However long an event goes on, it has one folder, unless somebody takes that away.</summary>
    [Test]
    public void ALongEvent_StaysInOneFolder()
    {
        var folder = Create();
        for (var number = 1; number <= 501; number++) folder.Add(Photo(number), During);

        Assert.That(File.Exists(Path.Combine(folder.Path, "photos", "photo-501.jpg")), Is.True);
        Assert.That(folder.IsOver, Is.False);

        Directory.Delete(Path.Combine(folder.Path, "photos"), recursive: true);
        Assert.That(folder.IsOver, Is.True);
    }

    private static EyePhoto Photo(long number) => new(new byte[] { 1, 2 }, "") { CaptureSequence = number };

    private static string[] FilesIn(EventFolder folder) =>
    [
        .. Directory.GetFiles(folder.Path, "*", SearchOption.AllDirectories)
            .Select(file => Path.GetRelativePath(folder.Path, file).Replace('\\', '/')).Order(StringComparer.Ordinal)
    ];

    private EventFolder Create(Action<string>? makePrivate = null) => EventFolder.Create(_root,
        new KeptEvent(Began, NoticingSensors.Radar, "looker", "manager", []), new TwoHoursAhead(Began), makePrivate);
}

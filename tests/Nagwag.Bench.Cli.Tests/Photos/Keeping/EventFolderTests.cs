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
        var theirs = Path.Combine(folder.Path, "photo-1.jpg");
        File.WriteAllText(theirs, "mine");

        Assert.Throws<IOException>(() => folder.Add(new EyePhoto(new byte[] { 1, 2 }, ""), During));

        Assert.Multiple(() =>
        {
            Assert.That(File.ReadAllText(theirs), Is.EqualTo("mine"));
            Assert.That(Directory.GetFiles(folder.Path).Select(Path.GetFileName),
                Is.EquivalentTo(new[] { "photo-1.jpg", "what-it-saw.json" }));
            Assert.That(KeptEvent.Read(folder.Path)!.Photos, Is.Empty);
        });
    }

    private EventFolder Create(Action<string>? makePrivate = null) => EventFolder.Create(_root,
        new KeptEvent(Began, NoticingSensors.Radar, "looker", "manager", []), new TwoHoursAhead(Began), makePrivate);
}

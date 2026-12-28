using Nagwag.Bench.Cli.Photos;
using Nagwag.Testing;

namespace Nagwag.Bench.Cli.Tests.Photos;

/// <summary>
/// The photos' folder moved, so a start also clears the one they were in before. Only photos of ours go from there,
/// nothing is followed through a link, and the folder goes once it is empty.
/// </summary>
public sealed class OldPhotoFolderTests
{
    private const string Leftover = "photo-20261223T201500Z-0123456789abcdef.jpg";

    private string _data = "";

    /// <summary>Where the photos were, in the folder that stands in for the person's own.</summary>
    private string Old => Path.Combine(_data, "Nagwag", "bench-photos");

    /// <summary>A temporary folder stands in for the person's own data folder.</summary>
    [SetUp]
    public void MakeThePersonsFolder() => _data = Directory.CreateTempSubdirectory("old-photos-").FullName;

    /// <summary>The folder goes, with whatever a test left in it.</summary>
    [TearDown]
    public void RemoveThePersonsFolder() => Directory.Delete(_data, recursive: true);

    /// <summary>The old photos go, and then the empty folder. What stands beside it stays.</summary>
    [Test]
    public void TheOldPhotos_GoAtAStart_AndTheEmptyFolderWithThem()
    {
        Plant(Old, Leftover);
        var beside = Plant(Path.Combine(_data, "Nagwag", "bench-logs"), "chat.log");

        Start();

        Assert.Multiple(() =>
        {
            Assert.That(Directory.Exists(Old), Is.False);
            Assert.That(File.Exists(beside), Is.True);
        });
    }

    /// <summary>A file that isn't ours stays, one further down too, and so the folder stays.</summary>
    [Test]
    public void WhatIsntOurs_StaysInTheOldFolder()
    {
        var theirs = Plant(Old, "holiday.jpg");
        var further = Plant(Path.Combine(Old, "mine"), Leftover);
        var ours = Plant(Old, Leftover);

        Start();

        Assert.Multiple(() =>
        {
            Assert.That(File.Exists(ours), Is.False);
            Assert.That(File.Exists(theirs), Is.True);
            Assert.That(File.Exists(further), Is.True);
        });
    }

    /// <summary>A photo a chat from before still holds stays, and with it the folder.</summary>
    [Test]
    [Platform("Win", Reason = "Linux deletes a file somebody still reads.")]
    public void AnOldPhotoSomebodyHolds_Stays()
    {
        var held = Plant(Old, Leftover);
        using var viewer = new FileStream(held, FileMode.Open, FileAccess.Read, FileShare.Read);

        Start();

        Assert.That(File.Exists(held), Is.True);
    }

    /// <summary>Where a link leads isn't our folder, whether it is the old folder or the one above it.</summary>
    [TestCase("bench-photos")]
    [TestCase("")]
    public void ThroughALink_NothingIsDeleted(string inside)
    {
        var elsewhere = Path.Combine(_data, "elsewhere");
        var theirs = Plant(Path.Combine(elsewhere, inside), Leftover);
        var link = Path.TrimEndingDirectorySeparator(Path.Combine(_data, "Nagwag", inside));
        Directory.CreateDirectory(Path.GetDirectoryName(link)!);
        FolderLink.Make(link, elsewhere);
        if (inside.Length > 0) theirs = Plant(elsewhere, Leftover);

        Start();

        Assert.That(File.Exists(theirs), Is.True);
    }

    /// <summary>A start with no old folder makes none.</summary>
    [Test]
    public void WithNoOldFolder_NoneIsMade()
    {
        Start();

        Assert.That(Directory.Exists(Path.Combine(_data, "Nagwag")), Is.False);
    }

    /// <summary>A chat that starts and ends.</summary>
    private void Start() => PhotoFolder.Open(_data, leavesItsPhotos: false, TimeProvider.System).Dispose();

    /// <summary>Puts a file in this folder that nobody holds, and gives its path.</summary>
    private static string Plant(string folder, string name)
    {
        Directory.CreateDirectory(folder);
        var path = Path.Combine(folder, name);
        File.WriteAllText(path, "planted");
        return path;
    }
}

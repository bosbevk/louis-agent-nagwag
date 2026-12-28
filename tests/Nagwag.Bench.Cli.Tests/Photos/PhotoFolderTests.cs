using System.Runtime.Versioning;
using System.Security.AccessControl;
using System.Security.Principal;
using Nagwag.Bench.Cli.Photos;
using Nagwag.Bench.Cli.Photos.Failures;
using Nagwag.Packs.Watch.Photos;
using Nagwag.Testing;

namespace Nagwag.Bench.Cli.Tests.Photos;

/// <summary>
/// A photo stays for as long as the chat that asked for it, and goes with that chat or at the next start. Only photos
/// of ours that no other chat holds are ever deleted.
/// </summary>
public sealed class PhotoFolderTests
{
    private const string Leftover = "photo-20261223T201500Z-0123456789abcdef.jpg";

    /// <summary>The smallest thing that starts and ends as a JPEG does.</summary>
    private static readonly EyePhoto Photo =
        new(new byte[] { 0xFF, 0xD8, 0xFF, 1, 2, 3, 0xFF, 0xD9 }, "Taken just now.");

    private string _data = "";

    /// <summary>Where the photos are, in the folder that stands in for the person's own.</summary>
    private string Photos => Path.Combine(_data, "louis-agent Eye", "bench-photos");

    /// <summary>A temporary folder stands in for the person's own data folder.</summary>
    [SetUp]
    public void MakeThePersonsFolder() => _data = Directory.CreateTempSubdirectory("bench-photos-").FullName;

    /// <summary>The folder goes, with whatever a test left in it.</summary>
    [TearDown]
    public void RemoveThePersonsFolder() => Directory.Delete(_data, recursive: true);

    /// <summary>A second chat clears what an earlier one left behind, and never the photo of one still open.</summary>
    [Test]
    public void ASecondChat_LeavesTheOpenChatsPhoto_AndClearsTheLeftover()
    {
        using var first = OpenAChat();
        var open = first.Keep(Photo);
        Plant(Leftover);

        using var second = OpenAChat();

        Assert.That(FilesLeft(), Is.EqualTo(new[] { Path.GetFileName(open) }));
    }

    /// <summary>A photo is kept byte for byte, under a name of ours, and a viewer can read it at once.</summary>
    [Test]
    public void AKeptPhoto_IsWhole_AndAViewerCanReadIt()
    {
        using var chat = OpenAChat();

        var path = chat.Keep(Photo);

        Assert.Multiple(() =>
        {
            Assert.That(chat.Fault, Is.Null);
            Assert.That(Path.GetDirectoryName(path), Is.EqualTo(Photos));
            Assert.That(PhotoName.IsOurs(Path.GetFileName(path)), Is.True, path);
            Assert.That(() => ReadAsAViewer(path), Is.EqualTo(Photo.Jpeg.ToArray()));
        });
    }

    /// <summary>
    /// A photo and its copy with marks are both kept, each as it is, and both go when the chat ends or, left behind, at
    /// the next start.
    /// </summary>
    [Test]
    public void AMarkedCopy_IsKeptBesideItsPhoto_AndGoesWithIt([Values] bool leavesItsPhotos)
    {
        byte[] marked = [0xFF, 0xD8, 0xFF, 9, 0xFF, 0xD9];
        var chat = PhotoFolder.Open(_data, leavesItsPhotos, TimeProvider.System);

        var copy = chat.KeepMarked(Photo, marked);

        var plain = copy.Replace("-marked", "");
        Assert.That(FilesLeft(),
            Is.EquivalentTo((string[])[Path.GetFileName(copy), Path.GetFileName(plain)]).And.Length.EqualTo(2));
        Assert.That((ReadAsAViewer(copy), ReadAsAViewer(plain)), Is.EqualTo((marked, Photo.Jpeg.ToArray())));

        chat.Dispose();
        Assert.That(FilesLeft(), Has.Length.EqualTo(leavesItsPhotos ? 2 : 0));
        using var next = OpenAChat();
        Assert.That(FilesLeft(), Is.Empty);
    }

    /// <summary>When either can't be written nothing of the two stays on the disk.</summary>
    [Test]
    public void AMarkedCopyThatCantBeWritten_LeavesNothing([Values(1, 2)] int failing)
    {
        var files = 0;
        using var chat = PhotoFolder.Open(_data, leavesItsPhotos: false, TimeProvider.System, path =>
            ++files == failing
                ? new HalfWritten(path)
                : new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.Read, bufferSize: 0));

        Assert.That(() => chat.KeepMarked(Photo, new byte[10]), Throws.InstanceOf<PhotoNotKeptException>());
        Assert.That(FilesLeft(), Is.Empty);
    }

    /// <summary>A chat that ends takes its own photos along, and another chat's stay.</summary>
    [Test]
    public void AChatThatEnds_TakesItsOwnPhotosAlone()
    {
        using var other = OpenAChat();
        var others = other.Keep(Photo);
        var ending = OpenAChat();
        ending.Keep(Photo);
        ending.Keep(Photo);
        Assert.That(FilesLeft(), Has.Length.EqualTo(3), "they are there to begin with");

        ending.Dispose();

        Assert.That(FilesLeft(), Is.EqualTo(new[] { Path.GetFileName(others) }));
    }

    /// <summary>
    /// A single question ends while its photo is still opening, so the photo stays, and the next start clears it.
    /// </summary>
    [Test]
    public void ASingleQuestion_LeavesItsPhoto_ForTheNextStart()
    {
        string kept;
        using (var question = PhotoFolder.Open(_data, leavesItsPhotos: true, TimeProvider.System))
        {
            kept = question.Keep(Photo);
        }

        Assert.That(FilesLeft(), Is.EqualTo(new[] { Path.GetFileName(kept) }));

        using var next = OpenAChat();

        Assert.That(FilesLeft(), Is.Empty);
    }

    /// <summary>A file that isn't ours is never touched, nor is one of ours in a folder further down.</summary>
    [Test]
    public void AFileThatIsntOurs_IsNeverTouched()
    {
        string[] theirs =
        [
            "holiday.jpg", "photo.jpg", "photo-20261224T201500Z-0123456789abcdef-copy.jpg",
            Path.Combine("mine", Leftover)
        ];
        foreach (var name in theirs)
            Plant(name);
        Plant(Leftover);

        OpenAChat().Dispose();

        Assert.That(FilesLeft(), Is.EquivalentTo(theirs));
    }

    /// <summary>A write that breaks halfway leaves no half photo, and the next photo is kept as ever.</summary>
    [Test]
    public void AWriteThatBreaksHalfway_LeavesNoHalfPhoto()
    {
        var breaks = true;
        using var chat = PhotoFolder.Open(_data, leavesItsPhotos: false, TimeProvider.System,
            path => breaks ? new HalfWritten(path) : new FileStream(path, FileMode.CreateNew));

        var failure = Assert.Catch(() => chat.Keep(Photo));

        Assert.Multiple(() =>
        {
            Assert.That((failure as PhotoNotKeptException)?.Why, Is.EqualTo(KeepingFault.NotWritten));
            Assert.That(failure?.InnerException, Is.InstanceOf<IOException>());
            Assert.That(FilesLeft(), Is.Empty);
        });

        breaks = false;
        Assert.That(() => ReadAsAViewer(chat.Keep(Photo)), Is.EqualTo(Photo.Jpeg.ToArray()));
    }

    /// <summary>
    /// A viewer that still holds a photo keeps it from being deleted. The chat ends well all the same, and a start
    /// after the viewer let go clears it.
    /// </summary>
    [Test]
    [Platform("Win", Reason = "Linux deletes a file somebody still reads.")]
    public void APhotoTheViewerHolds_StaysUntilTheNextStart()
    {
        var chat = OpenAChat();
        var kept = chat.Keep(Photo);

        using (new FileStream(kept, FileMode.Open, FileAccess.Read, FileShare.Read))
        {
            Assert.That(chat.Dispose, Throws.Nothing);
            OpenAChat().Dispose();
            Assert.That(FilesLeft(), Is.EqualTo(new[] { Path.GetFileName(kept) }));
        }

        OpenAChat().Dispose();
        Assert.That(FilesLeft(), Is.Empty);
    }

    /// <summary>
    /// When the computer doesn't say where a person's files go, or says it in half, no photo is kept and none is
    /// cleaned up, in the folder the program runs in least of all.
    /// </summary>
    [TestCase(null)]
    [TestCase("")]
    [TestCase("half-a-path")]
    [NonParallelizable]
    public void WithNoPlaceForThePersonsFiles_NothingIsKeptOrCleaned(string? personsData)
    {
        // The test stands in a folder of its own: where the tests are built, on Linux, the program's own file has the
        // very name of the photos' folder.
        var stoodIn = Environment.CurrentDirectory;
        Environment.CurrentDirectory = Directory.CreateDirectory(Path.Combine(_data, "stand-in")).FullName;
        try
        {
            var here = Path.GetFullPath(Path.Combine(personsData ?? "", "louis-agent Eye", "bench-photos"));
            Directory.CreateDirectory(here);
            File.WriteAllText(Path.Combine(here, Leftover), "an old photo");

            using var chat = PhotoFolder.Open(personsData, leavesItsPhotos: false, TimeProvider.System);

            var failure = Assert.Catch(() => chat.Keep(Photo));

            Assert.Multiple(() =>
            {
                Assert.That(chat.Fault, Is.EqualTo(KeepingFault.NoPlace));
                Assert.That((failure as PhotoNotKeptException)?.Why, Is.EqualTo(KeepingFault.NoPlace));
                Assert.That(Directory.GetFiles(here).Select(Path.GetFileName), Is.EqualTo(new[] { Leftover }));
            });
        }
        finally
        {
            Environment.CurrentDirectory = stoodIn;
        }
    }

    /// <summary>When the folder can't even be made, the program starts all the same and keeps no photo.</summary>
    [Test]
    public void AFolderThatCantBeMade_KeepsNoPhoto()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Photos)!);
        File.WriteAllText(Photos, "in the way");

        using var chat = OpenAChat();
        var failure = Assert.Catch(() => chat.Keep(Photo));

        Assert.Multiple(() =>
        {
            Assert.That(chat.Fault, Is.EqualTo(KeepingFault.NotPrivate));
            Assert.That((failure as PhotoNotKeptException)?.Why, Is.EqualTo(KeepingFault.NotPrivate));
            Assert.That(File.ReadAllText(Photos), Is.EqualTo("in the way"));
        });
    }

    /// <summary>
    /// A photo folder that is only a link keeps no photo, and nothing is deleted where it leads, not even what has a
    /// name like ours.
    /// </summary>
    [Test]
    public void AFolderThatIsALink_KeepsNoPhoto_AndNothingIsDeletedThroughIt()
    {
        var elsewhere = Directory.CreateDirectory(Path.Combine(_data, "elsewhere")).FullName;
        File.WriteAllText(Path.Combine(elsewhere, Leftover), "somebody else's");
        Directory.CreateDirectory(Path.GetDirectoryName(Photos)!);
        FolderLink.Make(Photos, elsewhere);

        using var chat = OpenAChat();
        var failure = Assert.Catch(() => chat.Keep(Photo));

        Assert.Multiple(() =>
        {
            Assert.That(chat.Fault, Is.EqualTo(KeepingFault.NotPrivate));
            Assert.That((failure as PhotoNotKeptException)?.Why, Is.EqualTo(KeepingFault.NotPrivate));
            Assert.That(Directory.GetFiles(elsewhere).Select(Path.GetFileName), Is.EqualTo(new[] { Leftover }));
        });
    }

    /// <summary>
    /// With a file in it that lets in others the folder isn't private, so no photo is kept in it. What an earlier chat
    /// left behind is cleaned up all the same.
    /// </summary>
    [Test]
    [Platform("Win", Reason = "On Linux a closed folder closes every file in it.")]
    [SupportedOSPlatform("windows")]
    public void AFolderThatStaysOpenToOthers_KeepsNoPhoto_AndIsStillCleaned()
    {
        OpenToEverybody(Plant("holiday.jpg"));
        Plant(Leftover);

        using var chat = OpenAChat();
        var failure = Assert.Catch(() => chat.Keep(Photo));

        Assert.Multiple(() =>
        {
            Assert.That(chat.Fault, Is.EqualTo(KeepingFault.NotPrivate));
            Assert.That((failure as PhotoNotKeptException)?.Why, Is.EqualTo(KeepingFault.NotPrivate));
            Assert.That(FilesLeft(), Is.EqualTo(new[] { "holiday.jpg" }));
        });
    }

    /// <summary>An old photo that lets in others goes first, so it never keeps the folder from being private.</summary>
    [Test]
    [Platform("Win", Reason = "On Linux a closed folder closes every file in it.")]
    [SupportedOSPlatform("windows")]
    public void ALeftoverOpenToOthers_DoesntStandInTheWay()
    {
        OpenToEverybody(Plant(Leftover));

        using var chat = OpenAChat();
        chat.Keep(Photo);

        Assert.Multiple(() =>
        {
            Assert.That(chat.Fault, Is.Null);
            Assert.That(FilesLeft(), Has.Length.EqualTo(1).And.None.EqualTo(Leftover));
        });
    }

    /// <summary>Lets everybody read this one file, whatever its folder says.</summary>
    [SupportedOSPlatform("windows")]
    private static void OpenToEverybody(string file)
    {
        var rights = new FileInfo(file).GetAccessControl();
        rights.AddAccessRule(new FileSystemAccessRule(new SecurityIdentifier(WellKnownSidType.WorldSid, null),
            FileSystemRights.Read, AccessControlType.Allow));
        new FileInfo(file).SetAccessControl(rights);
    }

    /// <summary>All of a file, read as a viewer opens one: others may read it meanwhile, but not write.</summary>
    private static byte[] ReadAsAViewer(string path)
    {
        using var file = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
        using var read = new MemoryStream();
        file.CopyTo(read);
        return read.ToArray();
    }

    /// <summary>The photo folder of a chat, which takes its photos along when it ends.</summary>
    private PhotoFolder OpenAChat() => PhotoFolder.Open(_data, leavesItsPhotos: false, TimeProvider.System);

    /// <summary>Puts a file in the photo folder that no chat holds, and gives its path.</summary>
    private string Plant(string name)
    {
        var path = Path.Combine(Photos, name);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, "planted");
        return path;
    }

    /// <summary>Every file that is in the photo folder now, and further down.</summary>
    private string[] FilesLeft()
    {
        if (!Directory.Exists(Photos)) return [];

        var files = Directory.GetFiles(Photos, "*", SearchOption.AllDirectories);
        return [.. files.Select(path => Path.GetRelativePath(Photos, path))];
    }
}

using System.Text.Json;
using System.Runtime.Versioning;
using System.Security.AccessControl;
using System.Security.Principal;
using Nagwag.Bench.Cli.Photos;
using Nagwag.Bench.Cli.Photos.Recording;
using Nagwag.Bench.Cli.Starting.Switches;
using Nagwag.Bench.Cli.Versioning;
using Nagwag.Bench.Testing.Pictures;
using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Packs.Watch.Marks;
using Nagwag.Packs.Watch.Movements.Recording;
using Nagwag.Packs.Watch.Photos;
using Nagwag.Packs.Watch.Reading.CloseUps;
using Nagwag.Packs.Watch.Reading.Failures;
using Nagwag.Packs.Watch.Spotting.Verdicts;
using Nagwag.Testing;

namespace Nagwag.Bench.Cli.Tests.Photos.Recording;

/// <summary>What a person explicitly keeps for one test of the watching.</summary>
public sealed class WatchTestRecordingTests
{
    private static readonly BuildStamp Build = new(1711, "test", false, null);
    private string _parent = "";

    /// <summary>Makes the folder the person can name.</summary>
    [SetUp]
    public void OpenParent() => _parent = Directory.CreateTempSubdirectory("watch-test-recording").FullName;

    /// <summary>Lets the test leave no photos on the machine.</summary>
    [TearDown]
    public void DeleteParent() => Directory.Delete(_parent, recursive: true);

    /// <summary>A chat is off by default, and a single question keeps its usual meaning.</summary>
    [Test]
    public void APlainStart_DoesNotKeepAnything()
    {
        Assert.That(WatchTestArguments.TryTake(["what moved?"], out var given, out var rest), Is.True);
        Assert.That(given, Is.Null);
        Assert.That(rest, Is.EqualTo(new[] { "what moved?" }));
        Assert.That(WatchTestRecording.Start(given, Build, "test model"), Is.Null);
        Assert.That(Directory.GetFileSystemEntries(_parent), Is.Empty);
    }

    /// <summary>A shared parent and older run keep their rights while the new run keeps its evidence private.</summary>
    [Test]
    [Platform("Win")]
    [SupportedOSPlatform("windows")]
    public async Task ANewRun_DoesNotInheritTheSharedParentsAccess()
    {
        var everyone = new SecurityIdentifier(WellKnownSidType.WorldSid, null);
        var parent = new DirectoryInfo(_parent);
        var rights = parent.GetAccessControl();
        rights.AddAccessRule(new FileSystemAccessRule(everyone, FileSystemRights.ReadAndExecute,
            InheritanceFlags.ContainerInherit | InheritanceFlags.ObjectInherit, PropagationFlags.None,
            AccessControlType.Allow));
        parent.SetAccessControl(rights);
        var older = parent.CreateSubdirectory("eye-test-recording-older");
        var before = AccessOf(parent);
        var olderBefore = AccessOf(older);

        var test = WatchTestRecording.Start(_parent, Build, "test model")!;
        test.Record(new WatchPhotoRead(Frame(1, [1]), WatchPhotoStage.Story, null, null));
        await test.DisposeAsync();

        var run = new DirectoryInfo(test.Folder);
        Assert.Multiple(() =>
        {
            Assert.That(AccessOf(parent), Is.EqualTo(before));
            Assert.That(AccessOf(older), Is.EqualTo(olderBefore));
            Assert.That(run.GetAccessControl().AreAccessRulesProtected, Is.True);
            Assert.That(Allows(run.GetAccessControl(), everyone), Is.False);
            Assert.That(run.GetFiles().All(file => !Allows(file.GetAccessControl(), everyone)), Is.True);
        });
    }

    /// <summary>Hosts without the Windows local-drive and privacy checks create no recording.</summary>
    [Test]
    [Platform(Exclude = "Win")]
    public void AStartOutsideWindows_LeavesNoRecording()
    {
        Assert.That(WatchTestRecording.Start(_parent, Build, "test model"), Is.Null);
        Assert.That(Directory.GetFileSystemEntries(_parent), Is.Empty);
    }

    [SupportedOSPlatform("windows")]
    private static string AccessOf(DirectoryInfo path) =>
        path.GetAccessControl().GetSecurityDescriptorSddlForm(AccessControlSections.Access);

    [SupportedOSPlatform("windows")]
    private static bool Allows(FileSystemSecurity rights, SecurityIdentifier who) =>
        rights.GetAccessRules(includeExplicit: true, includeInherited: true, typeof(SecurityIdentifier))
            .Cast<FileSystemAccessRule>().Any(rule => rule.AccessControlType is AccessControlType.Allow &&
                                                       rule.IdentityReference == who);

    /// <summary>A linked ancestor is refused even when the destination below it already exists.</summary>
    [Test]
    [Platform("Win")]
    public void ALinkedParent_CannotSendEvidenceElsewhere()
    {
        var target = Directory.CreateDirectory(Path.Combine(_parent, "target", "child"));
        var link = Path.Combine(_parent, "link");
        FolderLink.Make(link, target.Parent!.FullName);
        try
        {
            Assert.That(WatchTestRecording.Start(Path.Combine(link, "child"), Build, "test model"), Is.Null);
            Assert.That(target.GetFileSystemInfos(), Is.Empty);
        }
        finally
        {
            Directory.Delete(link);
        }
    }

    /// <summary>Completing in another order still pairs each reading and image to the right capture.</summary>
    [Test]
    [Platform("Win")]
    public async Task ReadStills_StayInCaptureOrder_AndShareOneOriginal()
    {
        string[] args = ["--record-eye-test", _parent];
        Assert.That(WatchTestArguments.TryTake(args, out var given, out var rest), Is.True);
        Assert.That(rest, Is.Empty);

        var later = Frame(8, [8, 0]);
        var source = EvalPictures.Read(EvalPicture.Sign);
        var earlier = Frame(5, source);
        var area = new ViewArea(0.1, 0.2, 0.4, 0.4);
        var box = new PhotoMark(area, MarkKind.Writing, "a sign", "it has writing", PersonAt: null);
        var marks = new LabelledMarks([new LabelledMark(box, "A")]);
        var test = WatchTestRecording.Start(given, Build, "test model");
        Assert.That(test, Is.Not.Null);

        test!.Record(new WatchPhotoRead(later, WatchPhotoStage.Story, null, "nothing visible"));
        test.Record(new WatchPhotoRead(earlier, WatchPhotoStage.First, null, null));
        test.Record(new WatchPhotoRead(earlier, WatchPhotoStage.Look, marks, "there is a sign"));
        await test.DisposeAsync();

        using var index = ReadIndex(test.Folder);
        var (one, two) = (index.RootElement.GetProperty("frames")[0], index.RootElement.GetProperty("frames")[1]);
        var details = one.GetProperty("readings");
        Assert.That(index.RootElement.GetProperty("model").GetString(), Is.EqualTo("test model"));
        Assert.That(index.RootElement.GetProperty("build").GetProperty("number").GetInt32(), Is.EqualTo(1711));
        Assert.That(one.GetProperty("captureSequence").GetInt64(), Is.EqualTo(5));
        Assert.That(two.GetProperty("captureSequence").GetInt64(), Is.EqualTo(8));
        Assert.That(one.GetProperty("takenAtUtc").GetString(), Does.EndWith("Z"));
        Assert.That(ReadImage(test.Folder, one, "original"), Is.EqualTo(source));
        Assert.That(ReadImage(test.Folder, two, "original"), Is.EqualTo(new byte[] { 8, 0 }));
        Assert.That(details.GetArrayLength(), Is.EqualTo(2));
        Assert.That(details[0].GetProperty("marked").ValueKind, Is.EqualTo(JsonValueKind.Null));
        Assert.That(details[1].GetProperty("explanation").GetString(), Is.EqualTo("there is a sign"));
        var marked = ReadImage(test.Folder, details[1], "marked");
        Assert.That(marked, Is.Not.EqualTo(source));
        Assert.That(marked[..3], Is.EqualTo(new byte[] { 0xff, 0xd8, 0xff }));
        Assert.That(two.GetProperty("readings")[0].GetProperty("marked").ValueKind, Is.EqualTo(JsonValueKind.Null));
        Assert.That(Directory.GetFiles(test.Folder, "*.jpg"), Has.Length.EqualTo(3));
    }

    /// <summary>The action records its exact collage and reuses the originals already in the index.</summary>
    [TestCase(null)]
    [TestCase(ReadingFailure.TimedOut)]
    [Platform("Win")]
    public async Task ActionEvidence_KeepsItsOrderedInputsAndResult(ReadingFailure? failure)
    {
        var earlier = Frame(3, [0x03, 0x30]);
        var unread = Frame(6, [0x06]);
        var current = Frame(8, [0x08]);
        byte[] collage = [0xff, 0xd8, 0x27, 0xff, 0xd9];
        var test = WatchTestRecording.Start(_parent, Build, "test model")!;
        test.Record(new WatchPhotoRead(current, WatchPhotoStage.Story, null, "current"));
        test.Record(new WatchPhotoRead(earlier, WatchPhotoStage.Story, null, "earlier"));
        var observation = failure is null ? "raises the orange handle" : null;
        test.Record(new WatchPhotoRead(current, WatchPhotoStage.Action, null, observation)
        {
            Action = new WatchActionRead(collage, [new(earlier, 2), new(unread, 4)], failure)
        });
        await test.DisposeAsync();

        using var index = ReadIndex(test.Folder);
        var frames = index.RootElement.GetProperty("frames");
        Assert.That(frames.EnumerateArray().Select(frame => frame.GetProperty("captureSequence").GetInt64()),
            Is.EqualTo(new long[] { 3, 6, 8 }));
        Assert.That(ReadImage(test.Folder, frames[1], "original"), Is.EqualTo(unread.Jpeg.ToArray()));
        Assert.That(frames[1].GetProperty("readings").GetArrayLength(), Is.Zero);
        Assert.That(ReadImage(test.Folder, frames[2], "original"), Is.EqualTo(current.Jpeg.ToArray()));
        var reading = frames[2].GetProperty("readings")[1];
        var action = reading.GetProperty("action");
        Assert.That(ReadImage(test.Folder, action, "collage"), Is.EqualTo(collage));
        Assert.That(action.GetProperty("prior").EnumerateArray().Select(frame =>
            (frame.GetProperty("captureSequence").GetInt64(), frame.GetProperty("tileNumber").GetInt64())),
            Is.EqualTo(new[] { (3L, 2L), (6L, 4L) }));
        Assert.That(reading.GetProperty("explanation").GetString(), Is.EqualTo(observation));
        Assert.That(action.GetProperty("failure").GetString(), Is.EqualTo(failure is null ? null : "timedOut"));
        Assert.That(Directory.GetFiles(test.Folder, "*.jpg"), Has.Length.EqualTo(4));
    }

    /// <summary>Photos sent one by one had no collage, so the index names none and there is no file of one.</summary>
    [Test]
    [Platform("Win")]
    public async Task AnActionWithNoCollage_KeepsItsPhotosAlone()
    {
        var test = WatchTestRecording.Start(_parent, Build, "test model")!;
        test.Record(new WatchPhotoRead(Frame(8, [8]), WatchPhotoStage.Action, null, "opens the gate")
        {
            Action = new WatchActionRead(null, [new(Frame(6, [6]), 4)], null)
        });
        await test.DisposeAsync();

        using var index = ReadIndex(test.Folder);
        var action = index.RootElement.GetProperty("frames")[1].GetProperty("readings")[0].GetProperty("action");
        Assert.That(action.GetProperty("collage").ValueKind, Is.EqualTo(JsonValueKind.Null));
        Assert.That(action.GetProperty("prior")[0].GetProperty("captureSequence").GetInt64(), Is.EqualTo(6));
        Assert.That(Directory.GetFiles(test.Folder, "*.jpg"), Has.Length.EqualTo(2));
    }

    /// <summary>An action bundle that cannot fit leaves the previous complete index and its files alone.</summary>
    [Test]
    [Platform("Win")]
    public async Task AnActionThatCannotFit_LeavesNoPartialBundle()
    {
        var current = Frame(8, [8]);
        var test = WatchTestRecording.Start(_parent, Build, "test model", frames: 5, bytes: 3)!;
        test.Record(new WatchPhotoRead(current, WatchPhotoStage.Story, null, "current"));
        test.Record(new WatchPhotoRead(current, WatchPhotoStage.Action, null, null)
        {
            Action = new WatchActionRead(new byte[] { 3, 4 }, [new(Frame(6, [6]), 4)], null)
        });
        await test.DisposeAsync();

        using var index = ReadIndex(test.Folder);
        var frames = index.RootElement.GetProperty("frames");
        Assert.That(frames.GetArrayLength(), Is.EqualTo(1));
        Assert.That(frames[0].GetProperty("readings").GetArrayLength(), Is.EqualTo(1));
        Assert.That(Directory.GetFiles(test.Folder, "*.jpg"), Has.Length.EqualTo(1));
        Assert.That(test.Status, Is.EqualTo(WatchTestStatus.Full));
    }

    /// <summary>Who the program says is there is kept with what the finder and the model said, word for word.</summary>
    [Test]
    [Platform("Win")]
    public async Task TheVerdict_IsKeptWithWhatEachSaid()
    {
        var opinion = new SecondOpinion([CloseUpSeen.Animal], Somebody: null, "a cat on the wall");
        var verdict = new WatchVerdict(SpotterSaid.PersonOrAnimal, ModelSaid.Nobody, PersonVerdict.Maybe, 0,
            opinion, 1);
        var test = WatchTestRecording.Start(_parent, Build, "test model")!;
        test.Record(new WatchPhotoRead(Frame(1, [1]), WatchPhotoStage.Story, null, null) { Verdict = verdict });
        await test.DisposeAsync();

        using var index = ReadIndex(test.Folder);
        var kept = index.RootElement.GetProperty("frames")[0].GetProperty("readings")[0].GetProperty("verdict");
        Assert.That(new[] { "finder", "model", "verdict", "what" }.Select(name => kept.GetProperty(name).GetString()),
            Is.EqualTo(new[] { "person_or_animal", "nobody", "maybe", "a cat on the wall" }));
        Assert.That(kept.GetProperty("closeUpsSeen")[0].GetString(), Is.EqualTo("animal"));
    }

    /// <summary>An incomplete command or missing destination leaves no photos.</summary>
    [Test]
    public void ATestNeedsAnExplicitExistingFolder()
    {
        Assert.That(WatchTestArguments.TryTake(["--record-eye-test"], out _, out _), Is.False);
        Assert.That(WatchTestArguments.TryTake(["--record-eye-test", "relative"], out _, out _), Is.False);
        Assert.That(WatchTestRecording.Start(Path.Combine(_parent, "missing"), Build, "model"), Is.Null);
        Assert.That(Directory.GetFileSystemEntries(_parent), Is.Empty);
    }

    /// <summary>A later start has no control over the files a person decided to export.</summary>
    [Test]
    [Platform("Win")]
    public async Task TheNextStart_LeavesTheExportInItsOwnFolder()
    {
        var test = WatchTestRecording.Start(_parent, Build, "test model");
        Assert.That(test, Is.Not.Null);
        test!.Record(new WatchPhotoRead(Frame(1, [1]), WatchPhotoStage.Story, null, null));
        await test.DisposeAsync();

        using (PhotoFolder.Open(_parent, leavesItsPhotos: false, TimeProvider.System))
            Assert.That(WatchTestRecording.Start(null, Build, "test model"), Is.Null);

        using var index = ReadIndex(test.Folder);
        Assert.That(ReadImage(test.Folder, index.RootElement.GetProperty("frames")[0], "original"),
            Is.EqualTo(new byte[] { 1 }));
    }

    /// <summary>When the destination becomes a file, the recorder lets the watch read and writes nowhere.</summary>
    [Test]
    [Platform("Win")]
    public async Task AWriteThatFails_StopsOnlyTheExport()
    {
        var test = WatchTestRecording.Start(_parent, Build, "test model");
        Assert.That(test, Is.Not.Null);
        Directory.Delete(test!.Folder, recursive: true);
        File.WriteAllText(test.Folder, "the destination isn't a directory any more");

        Assert.DoesNotThrow(() => test.Record(new WatchPhotoRead(Frame(1, [1]), WatchPhotoStage.Look, null, null)));
        await test.DisposeAsync();

        Assert.That(test.Status, Is.EqualTo(WatchTestStatus.WriteFailed));
        Assert.That(Directory.GetFileSystemEntries(_parent), Is.EqualTo(new[] { test.Folder }));
        Assert.That(File.ReadAllText(test.Folder), Is.EqualTo("the destination isn't a directory any more"));
    }

    /// <summary>A full export leaves the last complete frame and declines the next one.</summary>
    [TestCase(1, 100)]
    [TestCase(5, 2)]
    [Platform("Win")]
    public async Task AFullRun_LeavesNoFrameWithoutItsIndex(int frames, int bytes)
    {
        var test = WatchTestRecording.Start(_parent, Build, "test model", frames, bytes);
        Assert.That(test, Is.Not.Null);
        test!.Record(new WatchPhotoRead(Frame(1, [1, 2]), WatchPhotoStage.Look, null, null));
        test.Record(new WatchPhotoRead(Frame(2, [2]), WatchPhotoStage.Look, null, null));
        await test.DisposeAsync();

        Assert.That(test.Status, Is.EqualTo(WatchTestStatus.Full));
        using var index = ReadIndex(test.Folder);
        Assert.That(index.RootElement.GetProperty("frames").GetArrayLength(), Is.EqualTo(1));
        Assert.That(Directory.GetFiles(test.Folder, "*.jpg"), Has.Length.EqualTo(1));
    }

    /// <summary>One capture with a stable sequence and a timestamp from the Eye.</summary>
    private static EyePhoto Frame(long sequence, byte[] bytes) =>
        new(bytes, "") { CaptureSequence = sequence, TakenAt = DateTimeOffset.UnixEpoch.AddSeconds(sequence) };

    private static JsonDocument ReadIndex(string folder) =>
        JsonDocument.Parse(File.ReadAllText(Path.Combine(folder, "index.json")));

    private static byte[] ReadImage(string folder, JsonElement row, string key) =>
        File.ReadAllBytes(Path.Combine(folder, row.GetProperty(key).GetString()!));
}

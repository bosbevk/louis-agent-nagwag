using System.IO.Compression;
using System.Security.Cryptography;
using Nagwag.Bench.Checks.Unpacking;
using Nagwag.Spotter.RfDetr.Files;

namespace Nagwag.Spotter.RfDetr.Tests.Unpacking;

/// <summary>
/// The command a person runs once takes the runtime's files out of the one wheel we know, by our own names, and leaves
/// a runtime folder only when every one of them is right. The wheels here are small ones the test makes.
/// </summary>
public sealed class RuntimeUnpackerTests
{
    private static readonly (string Name, byte[] Bytes)[] Files =
        [("one.dll", [1, 2, 3, 4]), ("two.dll", [5, 6, 7, 8, 9])];

    private static readonly PinnedFile[] Pins =
        [.. Files.Select(file => new PinnedFile(file.Name, file.Bytes.Length, HashOf(file.Bytes)))];

    private string _folder = "";

    /// <summary>Gives each test a folder of its own.</summary>
    [SetUp]
    public void MakeTheFolder() => _folder = Directory.CreateTempSubdirectory("nagwag-wheel-").FullName;

    /// <summary>Takes it away.</summary>
    [TearDown]
    public void DeleteTheFolder() => Directory.Delete(_folder, recursive: true);

    /// <summary>A file that isn't the wheel is refused by its hash, and never opened as a zip.</summary>
    [Test]
    public async Task AnotherWheel_IsRefusedUnopened()
    {
        var wheel = Path.Combine(_folder, "some.whl");
        File.WriteAllBytes(wheel, [1, 2, 3]);

        var outcome = await UnpackAsync(wheel, HashOf([9]));

        Assert.That(outcome, Is.EqualTo(new UnpackOutcome(UnpackEnding.AnotherWheel)));
        Assert.That(Directory.EnumerateDirectories(_folder), Is.Empty);
    }

    /// <summary>One file of another hash, and no runtime folder is left, not even a half one.</summary>
    [Test]
    public async Task AFileWithAnotherHash_LeavesNoRuntimeFolder()
    {
        var wheel = MakeWheel(("one.dll", [1, 2, 3, 4]), ("two.dll", [5, 6, 7, 8, 0]));

        var outcome = await UnpackAsync(wheel, HashOf(File.ReadAllBytes(wheel)));

        Assert.That(outcome, Is.EqualTo(new UnpackOutcome(UnpackEnding.AnotherFile, "two.dll")));
        Assert.That(Directory.EnumerateDirectories(_folder), Is.Empty);
    }

    /// <summary>A file of another length, or none, is refused before anything is written.</summary>
    [TestCase(true)]
    [TestCase(false)]
    public async Task AFileOfAnotherLengthOrNone_WritesNothing(bool isThere)
    {
        (string, byte[])[] second = isThere ? [("two.dll", [5, 6])] : [];
        var wheel = MakeWheel([("one.dll", [1, 2, 3, 4]), .. second]);

        var outcome = await UnpackAsync(wheel, HashOf(File.ReadAllBytes(wheel)));

        Assert.That(outcome, Is.EqualTo(new UnpackOutcome(UnpackEnding.AnotherFile, "two.dll")));
        Assert.That(Directory.EnumerateDirectories(_folder), Is.Empty);
    }

    /// <summary>The runtime folder gets our files and no other the wheel holds, whatever a name in it says.</summary>
    [Test]
    public async Task TheRightWheel_GivesExactlyOurFiles()
    {
        var wheel = MakeWheel([.. Files, ("three.dll", [1]), ("../../outside.dll", [2])]);

        var outcome = await UnpackAsync(wheel, HashOf(File.ReadAllBytes(wheel)));

        Assert.That(outcome, Is.EqualTo(new UnpackOutcome(UnpackEnding.Unpacked)));
        Assert.That(
            Directory.EnumerateFileSystemEntries(Path.Combine(_folder, "runtime")).Select(Path.GetFileName),
            Is.EquivalentTo(new[] { "one.dll", "two.dll" }));
        Assert.That(Directory.EnumerateDirectories(_folder).Count(), Is.EqualTo(1));
        Assert.That(File.ReadAllBytes(Path.Combine(_folder, "runtime", "two.dll")), Is.EqualTo(Files[1].Bytes));
    }

    /// <summary>The card's files come out of two packages into one folder, if both are the ones we know.</summary>
    [TestCase(true)]
    [TestCase(false)]
    public async Task TwoPackages_FillOneFolder_OrNone(bool isTheSecondOurs)
    {
        var one = MakeZip("one.nupkg", "native/", Files[0]);
        var two = MakeZip("two.nupkg", "bin/", Files[1]);

        var outcome = await RuntimeUnpacker.UnpackAsync(
            [
                new UnpackSource(one, HashOf(File.ReadAllBytes(one)), "native/", [Pins[0]]),
                new UnpackSource(two, HashOf(isTheSecondOurs ? File.ReadAllBytes(two) : [9]), "bin/", [Pins[1]])
            ],
            Path.Combine(_folder, "card"), CancellationToken.None);

        string[] made = isTheSecondOurs ? ["one.dll", "two.dll"] : [];
        Assert.That(outcome.Ending, Is.EqualTo(isTheSecondOurs ? UnpackEnding.Unpacked : UnpackEnding.AnotherWheel));
        Assert.That(
            Directory.EnumerateFiles(_folder, "*.dll", SearchOption.AllDirectories).Select(Path.GetFileName),
            Is.EquivalentTo(made));
    }

    /// <summary>What a run that was cut off left half done doesn't stand in the way of the next one.</summary>
    [Test]
    public async Task AHalfDoneRun_IsDoneAgain()
    {
        Directory.CreateDirectory(Path.Combine(_folder, "runtime.new"));
        File.WriteAllBytes(Path.Combine(_folder, "runtime.new", "stray.dll"), [1]);
        var wheel = MakeWheel(Files);

        var outcome = await UnpackAsync(wheel, HashOf(File.ReadAllBytes(wheel)));

        Assert.That(outcome, Is.EqualTo(new UnpackOutcome(UnpackEnding.Unpacked)));
        Assert.That(Directory.EnumerateFiles(Path.Combine(_folder, "runtime")).Count(), Is.EqualTo(2));
    }

    /// <summary>A runtime folder that is there stays as it is.</summary>
    [Test]
    public async Task ARuntimeAlreadyThere_IsNeverWrittenOver()
    {
        var old = Path.Combine(_folder, "runtime", "one.dll");
        Directory.CreateDirectory(Path.GetDirectoryName(old)!);
        File.WriteAllBytes(old, [7]);
        var wheel = MakeWheel(Files);

        var outcome = await UnpackAsync(wheel, HashOf(File.ReadAllBytes(wheel)));

        Assert.That(outcome, Is.EqualTo(new UnpackOutcome(UnpackEnding.AlreadyThere)));
        Assert.That(File.ReadAllBytes(old), Is.EqualTo(new byte[] { 7 }));
    }

    /// <summary>A wheel that isn't there is said, and nothing is made.</summary>
    [Test]
    public async Task AMissingWheel_IsSaid()
    {
        var outcome = await UnpackAsync(Path.Combine(_folder, "none.whl"), HashOf([9]));

        Assert.That(outcome, Is.EqualTo(new UnpackOutcome(UnpackEnding.NoWheel)));
        Assert.That(Directory.EnumerateDirectories(_folder), Is.Empty);
    }

    /// <summary>The SHA-256 of these bytes, in small letters.</summary>
    private static string HashOf(byte[] bytes) => Convert.ToHexStringLower(SHA256.HashData(bytes));

    /// <summary>Makes a wheel in the test's folder, each of these files where a wheel of Intel's keeps them.</summary>
    private string MakeWheel(params (string Name, byte[] Bytes)[] entries) =>
        MakeZip("made.whl", "openvino/libs/", entries);

    /// <summary>Makes a zip of this name in the test's folder, with these files in this folder of its own.</summary>
    private string MakeZip(string called, string inside, params (string Name, byte[] Bytes)[] entries)
    {
        var wheel = Path.Combine(_folder, called);
        using var zip = ZipFile.Open(wheel, ZipArchiveMode.Create);
        foreach (var (name, bytes) in entries)
        {
            using var entry = zip.CreateEntry(inside + name).Open();
            entry.Write(bytes);
        }

        return wheel;
    }

    /// <summary>Unpacks a wheel of this hash into the test's folder.</summary>
    private Task<UnpackOutcome> UnpackAsync(string wheel, string hash) =>
        RuntimeUnpacker.UnpackAsync(
            [new UnpackSource(wheel, hash, "openvino/libs/", Pins)], Path.Combine(_folder, "runtime"),
            CancellationToken.None);
}

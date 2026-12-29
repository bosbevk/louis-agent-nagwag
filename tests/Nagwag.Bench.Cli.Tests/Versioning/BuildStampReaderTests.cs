using Nagwag.Bench.Cli.Versioning;

namespace Nagwag.Bench.Cli.Tests.Versioning;

/// <summary>What the program reads of its own build: what the publish command passed, and its file's time.</summary>
public sealed class BuildStampReaderTests
{
    private const string Commit = "9ab4bc495dfc6b6eaeb372d3e6e4812efe640327";

    private static readonly DateTime Written = new(2026, 12, 29, 6, 8, 0, DateTimeKind.Utc);

    private string _folder = null!;

    /// <summary>A folder of its own for the program's file.</summary>
    [SetUp]
    public void MakeTheFolder() =>
        _folder = Directory.CreateTempSubdirectory("nagwag-stamp-").FullName;

    /// <summary>Takes it away again.</summary>
    [TearDown]
    public void DeleteTheFolder() => Directory.Delete(_folder, recursive: true);

    /// <summary>The number and the changes are what was passed, the commit what the SDK put behind.</summary>
    [TestCase($"0.1.48+{Commit}", 48, false, "9ab4bc49")]
    [TestCase($"0.1.48-changes+{Commit}", 48, true, "9ab4bc49")]
    [TestCase("0.1.1635", 1635, false, null)]
    public void APassedNumber_IsRead(string said, int number, bool hasChanges, string? commit)
    {
        var stamp = BuildStampReader.Read(said, programFile: null);

        Assert.That(stamp, Is.EqualTo(new BuildStamp(number, commit, hasChanges, BuiltAt: null)));
    }

    /// <summary>With nothing passed the SDK's own version stands there, and only its commit counts.</summary>
    [Test]
    public void NothingPassed_GivesNoNumber_ButTheCommit()
    {
        var stamp = BuildStampReader.Read($"1.0.0+{Commit}", programFile: null);

        Assert.That(stamp, Is.EqualTo(new BuildStamp(null, "9ab4bc49", HasChanges: false, BuiltAt: null)));
    }

    /// <summary>A made-up or odd value is never read as a number, and never stops the start.</summary>
    [TestCase(null)]
    [TestCase("")]
    [TestCase("0.1.")]
    [TestCase("0.1.many")]
    [TestCase("0.1.99999999999")]
    [TestCase("0.1.48-other")]
    [TestCase("2.0.48")]
    [TestCase("+")]
    public void AnOddValue_GivesNoNumber(string? said) =>
        Assert.That(BuildStampReader.Read(said, programFile: null),
            Is.EqualTo(new BuildStamp(null, null, HasChanges: false, BuiltAt: null)));

    /// <summary>The program was built when its file was last written, and a copy of the file says the same.</summary>
    [Test]
    public void TheProgramsFile_SaysWhenItWasBuilt_AndSoDoesACopy()
    {
        var program = Plant("louis-agent Eye.exe");
        var copy = Path.Combine(_folder, "copy.exe");
        File.Copy(program, copy);

        Assert.Multiple(() =>
        {
            Assert.That(BuildStampReader.Read(null, program).BuiltAt, Is.EqualTo(new DateTimeOffset(Written)));
            Assert.That(BuildStampReader.Read(null, copy).BuiltAt, Is.EqualTo(new DateTimeOffset(Written)));
        });
    }

    /// <summary>A file that isn't there, or is .NET's own program and not ours, says nothing of the build.</summary>
    [Test]
    public void AFileThatIsNotTheProgram_GivesNoTime()
    {
        var dotnet = Plant("dotnet.exe");

        Assert.Multiple(() =>
        {
            Assert.That(BuildStampReader.Read(null, Path.Combine(_folder, "gone.exe")).BuiltAt, Is.Null);
            Assert.That(BuildStampReader.Read(null, dotnet).BuiltAt, Is.Null);
        });
    }

    /// <summary>A file of this name, last written when the tests say.</summary>
    private string Plant(string name)
    {
        var file = Path.Combine(_folder, name);
        File.WriteAllText(file, "");
        File.SetLastWriteTimeUtc(file, Written);
        return file;
    }
}

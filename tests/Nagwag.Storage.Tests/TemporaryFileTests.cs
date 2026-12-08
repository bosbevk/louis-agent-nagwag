using Nagwag.Storage.Testing;

namespace Nagwag.Storage.Tests;

/// <summary>
/// The temporary file has one fixed name per target, so a stray a power cut left is simply overwritten, and a target
/// that could be another's temporary file, or isn't a full path, is the caller's mistake.
/// </summary>
public sealed class TemporaryFileTests
{
    private string _folder = "";
    private string _target = "";
    private FolderPlatform _platform = null!;

    /// <summary>Each test has a folder of its own, holding a target whose content is "old".</summary>
    [SetUp]
    public void MakeTheFolder()
    {
        _folder = Directory.CreateTempSubdirectory("nagwag-storage-").FullName;
        _target = Path.Combine(_folder, "state.json");
        File.WriteAllText(_target, "old");
        _platform = new FolderPlatform();
    }

    /// <summary>The folder goes, with whatever a test left in it, and so does the fake.</summary>
    [TearDown]
    public void RemoveTheFolder()
    {
        Directory.Delete(_folder, recursive: true);
        _platform.Dispose();
    }

    /// <summary>The temporary file's name is the target's whole name with the suffix after it.</summary>
    [Test]
    public void TheSuffix_IsSaving() => Assert.That(DurableWriter.TemporarySuffix, Is.EqualTo(".saving"));

    /// <summary>A stray at the temporary name, empty or partial, is overwritten, and only the target is left.</summary>
    [TestCase("")]
    [TestCase("{\"half\": ")]
    [TestCase("a stray much longer than the content that replaces it")]
    public void AStray_IsOverwrittenByTheNextReplace(string stray)
    {
        File.WriteAllText($"{_target}{DurableWriter.TemporarySuffix}", stray);

        _platform.CreateWriter().Replace(_target, "new"u8);

        Assert.Multiple(() =>
        {
            Assert.That(File.ReadAllText(_target), Is.EqualTo("new"));
            Assert.That(Directory.GetFiles(_folder), Is.EqualTo(new[] { _target }));
        });
    }

    /// <summary>A target named like a temporary file is refused, so no target is another's temporary file.</summary>
    [Test]
    public void ATargetEndingInTheSuffix_IsRefused()
    {
        var target = $"{_target}{DurableWriter.TemporarySuffix}";

        var refusal = Assert.Throws<ArgumentException>(() => _platform.CreateWriter().Replace(target, "new"u8));

        Assert.Multiple(() =>
        {
            Assert.That(refusal!.ParamName, Is.EqualTo("target"));
            Assert.That(File.Exists(target), Is.False);
        });
    }

    /// <summary>
    /// A target that isn't a full path is refused, so its folder is never found from where the program runs.
    /// </summary>
    [TestCase("state.json")]
    [TestCase("data/state.json")]
    public void ATargetThatIsNotAFullPath_IsRefused(string target)
    {
        var refusal = Assert.Throws<ArgumentException>(() => _platform.CreateWriter().Replace(target, "new"u8));

        Assert.That(refusal!.ParamName, Is.EqualTo("target"));
    }

    /// <summary>
    /// A target with a NUL in it is refused: the kernel reads a name only up to it, so the temporary file and the
    /// target would be one file, written in place.
    /// </summary>
    [TestCase("state.json\0junk")]
    [TestCase("state.json.saving\0x")]
    [TestCase("folder\0/state.json")]
    public void ATargetWithANul_IsRefused(string relative)
    {
        var target = Path.Combine(_folder, relative);

        var refusal = Assert.Throws<ArgumentException>(() => _platform.CreateWriter().Replace(target, "new"u8));

        Assert.Multiple(() =>
        {
            Assert.That(refusal!.ParamName, Is.EqualTo("target"));
            Assert.That(File.ReadAllText(_target), Is.EqualTo("old"));
        });
    }

    /// <summary>A full path whose folder ends it, with no file's name, is refused too.</summary>
    [Test]
    public void ATargetWithNoFileName_IsRefused()
    {
        var target = $"{_folder}{Path.DirectorySeparatorChar}";

        var refusal = Assert.Throws<ArgumentException>(() => _platform.CreateWriter().Replace(target, "new"u8));

        Assert.That(refusal!.ParamName, Is.EqualTo("target"));
    }
}

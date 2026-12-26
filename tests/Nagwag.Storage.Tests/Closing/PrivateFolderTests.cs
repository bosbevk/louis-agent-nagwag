using Nagwag.Storage.Closing;
using Nagwag.Storage.Failures;

namespace Nagwag.Storage.Tests.Closing;

/// <summary>
/// What a private folder does on any system: it names what it can't close, and refuses a place nobody could have meant.
/// </summary>
public sealed class PrivateFolderTests
{
    private string _above = "";

    /// <summary>Each test works in a folder of its own, under the machine's temporary folder.</summary>
    [SetUp]
    public void MakeTheFolderAbove() => _above = Directory.CreateTempSubdirectory("nagwag-private-").FullName;

    /// <summary>The folder goes, with whatever a test left in it.</summary>
    [TearDown]
    public void RemoveTheFolderAbove() => Directory.Delete(_above, recursive: true);

    /// <summary>A folder that can't be made is named, with what the system said of it.</summary>
    [Test]
    public void AFileWhereTheFolderShouldBe_IsNamed()
    {
        var path = Path.Combine(_above, "photos");
        File.WriteAllText(path, "in the way");

        var failure = Assert.Catch(() => PrivateFolder.Make(path));

        Assert.Multiple(() =>
        {
            Assert.That((failure as FolderNotPrivateException)?.Place, Is.EqualTo(path));
            Assert.That(failure?.InnerException, Is.InstanceOf<IOException>());
            Assert.That(File.ReadAllText(path), Is.EqualTo("in the way"));
        });
    }

    /// <summary>What is in a folder already stays in it.</summary>
    [Test]
    public void WhatIsInItAlready_Stays()
    {
        var path = Path.Combine(_above, "photos");
        Directory.CreateDirectory(path);
        File.WriteAllText(Path.Combine(path, "one.jpg"), "kept");

        PrivateFolder.Make(path);

        Assert.That(File.ReadAllText(Path.Combine(path, "one.jpg")), Is.EqualTo("kept"));
    }

    /// <summary>A path the program's own folder would complete is the caller's mistake, and nothing is made.</summary>
    [TestCase("nagwag-private-photos")]
    [TestCase("./nagwag-private-photos")]
    public void APathThatIsntWhole_IsTheCallersMistake(string path)
    {
        try
        {
            Assert.That(() => PrivateFolder.Make(path),
                Throws.ArgumentException.With.Property(nameof(ArgumentException.ParamName)).EqualTo("path"));
            Assert.That(Directory.Exists(path), Is.False);
        }
        finally
        {
            if (Directory.Exists(path)) Directory.Delete(path);
        }
    }

    /// <summary>The top of a disk is nobody's private folder, and closing it would shut the whole disk.</summary>
    [Test]
    public void TheTopOfADisk_IsTheCallersMistake() =>
        Assert.That(() => PrivateFolder.Make(Path.GetPathRoot(_above)!),
            Throws.ArgumentException.With.Property(nameof(ArgumentException.ParamName)).EqualTo("path"));
}

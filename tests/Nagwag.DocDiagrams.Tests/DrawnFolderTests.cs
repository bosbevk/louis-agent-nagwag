namespace Nagwag.DocDiagrams.Tests;

/// <summary>Which folder the drawing tool draws: Nagwag's own docs unless it is given another.</summary>
[TestFixture]
public sealed class DrawnFolderTests
{
    private string _temporary = "";

    /// <summary>Makes a folder of its own for the test, with a repository inside it.</summary>
    [SetUp]
    public void MakeRepository()
    {
        _temporary = Path.Combine(Path.GetTempPath(), "docdiagrams-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(Path.Combine(_temporary, "repo", "src"));
        File.WriteAllText(Path.Combine(_temporary, "repo", "Nagwag.slnx"), "<Solution />");
    }

    /// <summary>Removes the test's folder.</summary>
    [TearDown]
    public void RemoveTemporary() => Directory.Delete(_temporary, recursive: true);

    /// <summary>With no option the tool draws the docs folder of the repository it is run inside.</summary>
    [Test]
    public void NoOption_DrawsTheDocsOfTheRepositoryFoundAbove()
    {
        string start = Path.Combine(_temporary, "repo", "src");

        var folder = DrawnFolder.From(["--check"], start);

        Assert.That(folder.Docs, Is.EqualTo(Path.Combine(_temporary, "repo", "docs")));
        Assert.That(folder.Root, Is.EqualTo(Path.Combine(_temporary, "repo")));
    }

    /// <summary>With no option and no repository above, the tool says where it looked.</summary>
    [Test]
    public void NoOptionAndNoRepository_IsRefusedNamingTheStart()
    {
        string outside = Path.Combine(_temporary, "outside");
        Directory.CreateDirectory(outside);

        var refused = Assert.Throws<ArgumentException>(() => DrawnFolder.From([], outside));

        Assert.That(refused.Message, Does.Contain("Nagwag.slnx").And.Contain(outside));
    }

    /// <summary>A given folder is drawn, whether or not a repository is above where the tool runs.</summary>
    [Test]
    public void AGivenFolder_IsTheOneDrawn()
    {
        string given = Path.Combine(_temporary, "elsewhere", "docs");
        Directory.CreateDirectory(given);

        var folder = DrawnFolder.From(["--docs", given, "--check"], Path.Combine(_temporary, "repo", "src"));

        Assert.That(folder.Docs, Is.EqualTo(given));
        Assert.That(folder.Root, Is.EqualTo(Path.Combine(_temporary, "elsewhere")));
    }

    /// <summary>A given folder that isn't a full path is read from where the tool runs.</summary>
    [Test]
    public void AGivenRelativeFolder_IsReadFromTheStart()
    {
        string start = Path.Combine(_temporary, "repo", "src");
        Directory.CreateDirectory(Path.Combine(_temporary, "repo", "notes"));

        var folder = DrawnFolder.From(["--docs", "../notes"], start);

        Assert.That(folder.Docs, Is.EqualTo(Path.Combine(_temporary, "repo", "notes")));
    }

    /// <summary>The option with no folder after it is refused, and says which option wants one.</summary>
    [TestCase("--docs")]
    [TestCase("--docs", "--check")]
    public void TheOptionWithoutAValue_IsRefusedNamingTheOption(params string[] arguments)
    {
        var refused = Assert.Throws<ArgumentException>(() => DrawnFolder.From(arguments, _temporary));

        Assert.That(refused.Message, Does.Contain("--docs").And.Contain("needs a folder"));
    }

    /// <summary>The same option with its folder is not refused.</summary>
    [Test]
    public void TheOptionWithItsValue_IsNotRefused() =>
        Assert.DoesNotThrow(() => DrawnFolder.From(["--docs", _temporary], _temporary));

    /// <summary>A given folder that doesn't exist is refused, and the message names it.</summary>
    [Test]
    public void AFolderThatDoesNotExist_IsRefusedNamingTheFolder()
    {
        string missing = Path.Combine(_temporary, "nowhere");

        var refused = Assert.Throws<ArgumentException>(() => DrawnFolder.From(["--docs", missing], _temporary));

        Assert.That(refused.Message, Does.Contain(missing).And.Contain("doesn't exist"));
    }

    /// <summary>The refusals differ: a missing value never reads as a missing folder.</summary>
    [Test]
    public void TheTwoRefusals_SayDifferentThings()
    {
        var noValue = Assert.Throws<ArgumentException>(() => DrawnFolder.From(["--docs"], _temporary));
        var noFolder = Assert.Throws<ArgumentException>(() => DrawnFolder.From(["--docs", "gone"], _temporary));

        Assert.That(noValue.Message, Does.Not.Contain("doesn't exist"));
        Assert.That(noFolder.Message, Does.Not.Contain("needs a folder"));
    }
}

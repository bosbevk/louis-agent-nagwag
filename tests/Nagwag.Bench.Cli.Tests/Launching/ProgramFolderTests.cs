using Microsoft.Extensions.Configuration;
using Nagwag.Bench.Cli.Launching;

namespace Nagwag.Bench.Cli.Tests.Launching;

/// <summary>
/// Where the program's own files are: beside it once published, in its project above it when built from source, and
/// never wherever it happens to be started.
/// </summary>
public sealed class ProgramFolderTests
{
    private string _base = "";

    [SetUp]
    public void MakeTheFolder() => _base = Directory.CreateTempSubdirectory("bench-folder-").FullName;

    [TearDown]
    public void DeleteIt() => Directory.Delete(_base, recursive: true);

    [Test]
    public void APublishedProgram_HasItsFilesBesideIt()
    {
        Plant("appsettings.json");

        Assert.That(ProgramFolder.Find(_base), Is.EqualTo(_base));
    }

    [Test]
    public void ABuiltProgram_FindsItsProject_AboveIt()
    {
        Plant("appsettings.json");
        Plant("Nagwag.Bench.Cli.csproj");
        var output = Directory.CreateDirectory(Path.Combine(_base, "bin", "Debug", "net11.0")).FullName;

        Assert.That(ProgramFolder.Find(output), Is.EqualTo(_base));
    }

    /// <summary>A settings file above it that is another program's is never taken for its own.</summary>
    [Test]
    public void WithNeither_ItIsItsOwnFolder_AndNoOtherPrograms()
    {
        Plant("appsettings.json");
        var published = Directory.CreateDirectory(Path.Combine(_base, "chat")).FullName;

        Assert.That(ProgramFolder.Find(published), Is.EqualTo(published));
    }

    [Test]
    public void ARelativePath_IsReadFromTheProgramsFolder_AndAWholeOneStays()
    {
        var whole = Path.Combine(_base, "their-logs");
        var settings = new ConfigurationManager();
        settings.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Agent:PricesFile"] = "prices.json",
            ["Agent:WorkspaceRoot"] = ".",
            ["Agent:LogDirectory"] = whole
        });

        ProgramFolder.PlacePaths(settings, _base);

        Assert.Multiple(() =>
        {
            Assert.That(settings["Agent:PricesFile"], Is.EqualTo(Path.Combine(_base, "prices.json")));
            Assert.That(settings["Agent:WorkspaceRoot"], Is.EqualTo(_base));
            Assert.That(settings["Agent:LogDirectory"], Is.EqualTo(whole));
        });
    }

    private void Plant(string file) => File.WriteAllText(Path.Combine(_base, file), "{}");
}

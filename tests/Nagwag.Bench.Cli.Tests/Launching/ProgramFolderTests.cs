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

    [TestCase("../../logs", "logs")]
    [TestCase("logs", "logs")]
    [TestCase("kept/logs", "kept/logs")]
    public void APublishedPrograms_LogsStayBesideIt(string set, string beside)
    {
        var settings = Logging(set);

        ProgramFolder.PlaceLogs(settings, _base, Path.Combine(_base, "data"));

        Assert.That(settings["Agent:LogDirectory"], Is.EqualTo(Path.GetFullPath(beside, _base)));
    }

    /// <summary>The framework refuses logs inside the workspace, which is the program's folder by default.</summary>
    [Test]
    public void WithItsLogsBesideIt_APublishedProgramsWorkspaceIsAFolderOfItsOwn()
    {
        var settings = Logging("../../logs");
        settings["Agent:WorkspaceRoot"] = ".";

        ProgramFolder.PlaceLogs(settings, _base, Path.Combine(_base, "data"));

        var workspace = Path.Combine(_base, "workspace");
        Assert.Multiple(() =>
        {
            Assert.That(settings["Agent:WorkspaceRoot"], Is.EqualTo(workspace));
            Assert.That(Directory.Exists(workspace), Is.True);
        });
    }

    /// <summary>A file in the place of the folder stands in for a folder it may not write in.</summary>
    [Test]
    public void WhereItMayNotWrite_TheLogsGoToThePersonsPrivateFolder()
    {
        Plant("logs");
        var data = Path.Combine(_base, "data");
        var settings = Logging("../../logs");

        ProgramFolder.PlaceLogs(settings, _base, data);

        var theirs = Path.Combine(data, "louis-agent Eye", "bench-logs");
        Assert.Multiple(() =>
        {
            Assert.That(settings["Agent:LogDirectory"], Is.EqualTo(theirs));
            Assert.That(Directory.Exists(theirs), Is.True);
        });
    }

    [Test]
    public void AProgramBuiltFromSource_KeepsItsLogsWhereTheSettingSays()
    {
        Plant("Nagwag.Bench.Cli.csproj");
        var settings = Logging("../../logs");

        ProgramFolder.PlaceLogs(settings, _base, Path.Combine(_base, "data"));

        Assert.That(settings["Agent:LogDirectory"], Is.EqualTo("../../logs"));
    }

    [Test]
    public void AWholePathThePersonSet_Stays()
    {
        var whole = Path.Combine(_base, "their-logs");
        var settings = Logging(whole);

        ProgramFolder.PlaceLogs(settings, _base, Path.Combine(_base, "data"));

        Assert.That(settings["Agent:LogDirectory"], Is.EqualTo(whole));
    }

    private static ConfigurationManager Logging(string directory)
    {
        var settings = new ConfigurationManager();
        settings["Agent:LogDirectory"] = directory;
        return settings;
    }

    private void Plant(string file) => File.WriteAllText(Path.Combine(_base, file), "{}");
}

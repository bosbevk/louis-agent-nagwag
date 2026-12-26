using System.Text.Json;
using Nagwag.Rules.Tests.Projects;

namespace Nagwag.Rules.Tests.Programs.Starting;

/// <summary>
/// Keeps each console tool that reads its settings from the folder it is started in with a launch profile that starts
/// it in its own folder. Rider starts a profile that names no folder in the build output, where no settings are.
/// </summary>
public sealed class StartingFolderTests
{
    private const string Tool = "Nagwag.Bench.Cli";
    private const string PlainSdk = "Microsoft.NET.Sdk";
    private const string WebSdk = "Microsoft.NET.Sdk.Web";

    /// <summary>The project's own folder, as Rider and Visual Studio both read it.</summary>
    private const string OwnFolder = "$(ProjectDir)";

    /// <summary>The words of a fault, after the tool's name and before what the profile says.</summary>
    private const string RunStartsIn = $"{Tool}: launchSettings.json's profile Run starts it in";

    private string _base = "";

    /// <summary>A temporary folder for a planted tree, taken away after each test.</summary>
    [SetUp]
    public void MakeTheBase() => _base = TemporaryFolder.Make();

    /// <summary>Takes the planted tree away, when a test made one.</summary>
    [TearDown]
    public void DeleteTheBase() => TemporaryFolder.Remove(_base);

    /// <summary>Every such tool's profiles start it in its own folder; a failure names each that doesn't.</summary>
    [Test]
    public void TheConsoleTools_StartInTheirOwnFolder() =>
        Assert.That(FindProblems(RepositoryFiles.FindRoot()), Is.Empty);

    /// <summary>The bench's command line is among the tools read, so the check can't pass by reading nothing.</summary>
    [Test]
    public void TheScan_FindsTheBenchsCommandLine() =>
        Assert.That(ToolsWithSettings(RepositoryFiles.FindRoot()), Does.Contain(Tool));

    /// <summary>A profile that names the project's own folder passes.</summary>
    [Test]
    public void AProfileInItsOwnFolder_Passes()
    {
        PlantTool(PlainSdk, Profile($"\"workingDirectory\": \"{OwnFolder}\""));

        Assert.That(FindProblems(_base), Is.Empty);
    }

    /// <summary>A profile that names no folder, another one, or the key in a case nothing reads, is named.</summary>
    [Test]
    [TestCase("\"environmentVariables\": {}", "no folder it names")]
    [TestCase("\"workingDirectory\": \"$(OutDir)\"", "$(OutDir)")]
    [TestCase("\"WorkingDirectory\": \"$(ProjectDir)\"", "no folder it names")]
    public void AProfileThatStartsElsewhere_IsNamed(string line, string folder)
    {
        PlantTool(PlainSdk, Profile(line));

        Assert.That(FindProblems(_base),
            Is.EqualTo(new[] { $"{RunStartsIn} {folder}, not in its own, {OwnFolder}" }));
    }

    /// <summary>A tool with no launch profile is named, since Rider then starts it where it likes.</summary>
    [Test]
    [TestCase(null)]
    [TestCase("""{ "profiles": {} }""")]
    public void AToolWithNoProfile_IsNamed(string? launch)
    {
        PlantTool(PlainSdk, launch);

        Assert.That(FindProblems(_base),
            Is.EqualTo(new[] { $"{Tool}: no launch profile starts it in its own folder" }));
    }

    /// <summary>A web program, and one that hosts.md names, keep the rule hosts.md gives them.</summary>
    [Test]
    [TestCase(WebSdk, "Nagwag.Other")]
    [TestCase(PlainSdk, Tool)]
    public void AProgramOfHosts_IsLeftToHosts(string sdk, string named)
    {
        PlantTool(sdk, launch: null);
        Plant(".claude/rules/hosts.md", $"---\npaths: [\"src/{named}/**\"]\n---\n");

        Assert.That(FindProblems(_base), Is.Empty);
    }

    /// <summary>Each profile that starts its tool elsewhere, as a line saying where.</summary>
    private static List<string> FindProblems(string root) =>
        ToolsWithSettings(root).SelectMany(tool => FindProblems(root, tool)).ToList();

    /// <summary>One tool's faults: no profile at all, or each profile that isn't in the tool's own folder.</summary>
    private static IEnumerable<string> FindProblems(string root, string tool)
    {
        var profiles = ProfilesOf(Path.Combine(FolderOf(root, tool), "Properties", "launchSettings.json"));
        if (profiles.Count == 0) return [$"{tool}: no launch profile starts it in its own folder"];

        string start = $"{tool}: launchSettings.json's profile";
        return profiles.Where(profile => profile.Folder != OwnFolder)
            .Select(profile => (profile.Name, Folder: profile.Folder ?? "no folder it names"))
            .Select(profile => $"{start} {profile.Name} starts it in {profile.Folder}, not in its own, {OwnFolder}");
    }

    /// <summary>The console programs in src/ with an appsettings.json, bar those hosts.md names.</summary>
    private static List<string> ToolsWithSettings(string root) =>
        ProjectFile.ReadAll(Path.Combine(root, RepositoryFiles.SourceFolder))
            .Where(project => !project.UsesTheWebSdk && project.OutputType == "Exe")
            .Where(project => File.Exists(Path.Combine(project.Folder, "appsettings.json")))
            .Select(project => Path.GetFileNameWithoutExtension(project.FullPath))
            .Except(ProgramNames.FromHosts(root))
            .ToList();

    /// <summary>Each profile by its name, with the folder it starts the program in, or null for none.</summary>
    private static List<(string Name, string? Folder)> ProfilesOf(string file)
    {
        if (!File.Exists(file)) return [];

        // Read past comments and trailing commas, as the SDK reads it.
        var lenient = new JsonDocumentOptions
        {
            CommentHandling = JsonCommentHandling.Skip,
            AllowTrailingCommas = true
        };
        using var launch = JsonDocument.Parse(File.ReadAllText(file), lenient);
        return launch.RootElement.GetProperty("profiles").EnumerateObject()
            .Select(profile => (profile.Name, FolderIn(profile.Value)))
            .ToList();
    }

    /// <summary>The folder a profile names, or null.</summary>
    private static string? FolderIn(JsonElement profile) =>
        profile.TryGetProperty("workingDirectory", out var folder) ? folder.GetString() : null;

    /// <summary>A program's own folder.</summary>
    private static string FolderOf(string root, string program) =>
        Path.Combine(root, RepositoryFiles.SourceFolder, program);

    /// <summary>A launch file with one profile, Run, that holds this line beside its command.</summary>
    private static string Profile(string line) =>
        $$"""{ "profiles": { "Run": { "commandName": "Project", {{line}} } } }""";

    /// <summary>Plants the tool's project and settings, with its launch file when one is given.</summary>
    private void PlantTool(string sdk, string? launch)
    {
        Plant($"src/{Tool}/{Tool}.csproj",
            $"<Project Sdk=\"{sdk}\"><PropertyGroup><OutputType>Exe</OutputType></PropertyGroup></Project>");
        Plant($"src/{Tool}/appsettings.json", "{}");
        if (launch is not null) Plant($"src/{Tool}/Properties/launchSettings.json", launch);
    }

    /// <summary>Writes a file at this path, from the planted repository's root.</summary>
    private void Plant(string path, string text)
    {
        string file = Path.Combine(_base, path);
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        File.WriteAllText(file, text);
    }
}

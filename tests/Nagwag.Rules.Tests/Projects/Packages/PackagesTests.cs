namespace Nagwag.Rules.Tests.Projects.Packages;

/// <summary>
/// Keeps Directory.Packages.props the one list of Nagwag's packages, each from its mapped feed, by fixing which build
/// files may exist and what each may hold, so no file in the repository opens a way around the list or its feeds.
/// </summary>
public sealed class PackagesTests
{
    private const string Project = "src/Nagwag.A/Nagwag.A.csproj";
    private const string BuildPropsPath = "Directory.Build.props";
    private const string PackageListPath = "Directory.Packages.props";

    private string _base = "";

    /// <summary>A temporary folder for a planted tree, taken away after each test.</summary>
    [SetUp]
    public void MakeTheBase() => _base = TemporaryFolder.Make();

    /// <summary>Takes the planted tree away, when a test made one.</summary>
    [TearDown]
    public void DeleteTheBase() => TemporaryFolder.Remove(_base);

    /// <summary>The repository keeps its one list and its two feeds; a failure names each file and its fault.</summary>
    [Test]
    public void TheRepository_KeepsOneListAndItsFeeds()
    {
        var problems = FindProblems(RepositoryFiles.FindRoot());

        Assert.That(problems, Is.Empty);
    }

    /// <summary>The walk finds many project files, so it can't pass by reading nothing.</summary>
    [Test]
    public void TheWalk_ReadsManyProjectFiles()
    {
        var walk = BuildFileWalk.Of(RepositoryFiles.FindRoot());

        Assert.That(walk.ProjectFiles.Count(), Is.GreaterThan(20));
    }

    /// <summary>A tree with the root's three files and two projects, one of them a web program, passes.</summary>
    [Test]
    public void AGoodTree_Passes()
    {
        PlantAGoodTree();

        Assert.That(FindProblems(_base), Is.Empty);
    }

    /// <summary>A NuGet config below the root is named, whichever way its name is spelled.</summary>
    [Test]
    [TestCase("src/Nagwag.A/nuget.config")]
    [TestCase("tests/NuGet.Config")]
    [TestCase("docs/NuGet.config")]
    public void ANuGetConfigAwayFromTheRoot_IsNamed(string path)
    {
        PlantAGoodTree();
        Plant(path, NuGetConfig());

        Assert.That(FindProblems(_base), Is.EqualTo(new[] { $"{path}: a NuGet config away from the root" }));
    }

    /// <summary>A root with no NuGet config is named.</summary>
    [Test]
    public void NoNuGetConfigAtTheRoot_IsNamed()
    {
        PlantAGoodTree();
        File.Delete(Path.Combine(_base, "nuget.config"));

        Assert.That(FindProblems(_base),
            Is.EqualTo(new[] { "nuget.config: the root holds 0 NuGet configs, not one" }));
    }

    /// <summary>A section other than the sources, their sign-in and their mapping is named.</summary>
    [Test]
    [TestCase("fallbackPackageFolders")]
    [TestCase("config")]
    [TestCase("disabledPackageSources")]
    public void ASectionOtherThanTheThree_IsNamed(string section)
    {
        PlantAGoodTree();
        Plant("nuget.config", NuGetConfig(more: $"<{section}><add key=\"a\" value=\"b\" /></{section}>"));

        Assert.That(FindProblems(_base),
            Is.EqualTo(new[] { $"nuget.config: the section {section} is not allowed" }));
    }

    /// <summary>Sources not cleared first, or other than exactly nuget and framework, are named.</summary>
    [Test]
    [TestCase("nuget framework")]
    [TestCase("nuget clear framework")]
    [TestCase("clear nuget")]
    [TestCase("clear nuget framework other")]
    public void SourcesOtherThanTheTwo_AreNamed(string sources)
    {
        PlantAGoodTree();
        Plant("nuget.config", NuGetConfig(sources: sources));

        Assert.That(FindProblems(_base),
            Is.EqualTo(new[] { "nuget.config: packageSources is not <clear /> and then nuget and framework" }));
    }

    /// <summary>A mapping not cleared first, or not LouisAgent.* to framework and * to nuget, is named.</summary>
    [Test]
    [TestCase("framework=LouisAgent.* nuget=*")]
    [TestCase("clear nuget=LouisAgent.*,*")]
    [TestCase("clear framework=LouisAgent.*,Microsoft.* nuget=*")]
    [TestCase("clear framework=LouisAgent.* nuget=* other=Other.*")]
    public void AMappingOtherThanTheTwo_IsNamed(string mapping)
    {
        PlantAGoodTree();
        Plant("nuget.config", NuGetConfig(mapping: mapping));

        Assert.That(FindProblems(_base),
            Is.EqualTo(new[]
            {
                "nuget.config: packageSourceMapping is not <clear /> and then LouisAgent.* to framework and * to nuget"
            }));
    }

    /// <summary>An MSBuild file other than a project and the root's two is named, in any case.</summary>
    [Test]
    [TestCase("Directory.Build.targets")]
    [TestCase("DIRECTORY.BUILD.TARGETS")]
    [TestCase("Directory.Build.rsp")]
    [TestCase("src/Nagwag.A/Restore.RSP")]
    [TestCase("Directory.Solution.props")]
    [TestCase("src/Nagwag.A/Directory.Build.props")]
    [TestCase("src/Directory.Packages.props")]
    [TestCase("build/Shared.Props")]
    [TestCase("src/Nagwag.A/Nagwag.A.targets")]
    [TestCase("build/Tasks.proj")]
    public void AnMSBuildFileOtherThanTheAllowed_IsNamed(string path)
    {
        PlantAGoodTree();
        Plant(path, "<Project />");

        Assert.That(FindProblems(_base),
            Is.EqualTo(new[] { $"{path}: an MSBuild file other than a project and the root's two" }));
    }

    /// <summary>A root with no package list is named.</summary>
    [Test]
    public void NoPackageListAtTheRoot_IsNamed()
    {
        PlantAGoodTree();
        File.Delete(Path.Combine(_base, PackageListPath));

        Assert.That(FindProblems(_base), Is.EqualTo(new[] { "Directory.Packages.props: none at the root" }));
    }

    /// <summary>A local tool manifest is named wherever it sits, whatever the case of its name.</summary>
    [Test]
    [TestCase(".config/dotnet-tools.json")]
    [TestCase("dotnet-tools.json")]
    [TestCase("src/Nagwag.A/Dotnet-Tools.JSON")]
    public void AToolManifest_IsNamed(string path)
    {
        PlantAGoodTree();
        Plant(path, "{}");

        Assert.That(FindProblems(_base), Is.EqualTo(new[] { $"{path}: a local tool manifest" }));
    }

    /// <summary>An element that brings in another file is named, in any MSBuild file the build allows.</summary>
    [Test]
    [TestCase(Project, "<Import Project=\"../Other.props\" />", "Import")]
    [TestCase(Project, "<Sdk Name=\"Other.Sdk\" />", "Sdk")]
    [TestCase(BuildPropsPath, "<Import Project=\"Other.props\" />", "Import")]
    [TestCase(PackageListPath, "<import Project=\"Other.props\" />", "import")]
    public void AnElementThatBringsInAFile_IsNamed(string path, string body, string element)
    {
        PlantAGoodTree();
        Plant(path, BuildFile(path, body));

        Assert.That(FindProblems(_base), Is.EqualTo(new[] { $"{path}: an <{element}> element" }));
    }

    /// <summary>An SDK other than .NET's plain one and its web one is named.</summary>
    [Test]
    [TestCase("Microsoft.NET.Sdk.Worker")]
    [TestCase("Microsoft.Build.NoTargets/3.7.0")]
    [TestCase("Microsoft.NET.Sdk;Other.Sdk")]
    public void AnSdkOtherThanTheTwo_IsNamed(string sdk)
    {
        PlantAGoodTree();
        Plant(Project, ProjectFile(sdk: sdk));

        Assert.That(FindProblems(_base),
            Is.EqualTo(new[] { $"{Project}: the SDK {sdk} is not Microsoft.NET.Sdk or Microsoft.NET.Sdk.Web" }));
    }

    /// <summary>The list's two switches set in any other file are named, whatever their value.</summary>
    [Test]
    [TestCase(Project, "ManagePackageVersionsCentrally", "false")]
    [TestCase(Project, "CentralPackageVersionOverrideEnabled", "true")]
    [TestCase(BuildPropsPath, "managepackageversionscentrally", "true")]
    public void TheListsSwitchesElsewhere_AreNamed(string path, string name, string value)
    {
        PlantAGoodTree();
        Plant(path, BuildFile(path, $"<PropertyGroup><{name}>{value}</{name}></PropertyGroup>"));

        Assert.That(FindProblems(_base),
            Is.EqualTo(new[] { $"{path}: sets {name} outside Directory.Packages.props" }));
    }

    /// <summary>In the list, a switch that is missing or holds another value is named.</summary>
    [Test]
    [TestCase("false", "false", "ManagePackageVersionsCentrally", "true")]
    [TestCase(null, "false", "ManagePackageVersionsCentrally", "true")]
    [TestCase("true", "true", "CentralPackageVersionOverrideEnabled", "false")]
    [TestCase("true", null, "CentralPackageVersionOverrideEnabled", "false")]
    public void ASwitchOffItsValueInTheList_IsNamed(string? managed, string? overrides, string name, string value)
    {
        PlantAGoodTree();
        Plant(PackageListPath, PackageList(managed, overrides));

        Assert.That(FindProblems(_base),
            Is.EqualTo(new[] { $"Directory.Packages.props: {name} is not set to {value}" }));
    }

    /// <summary>A property that steers the restore or where the list is found is named in any file.</summary>
    [Test]
    [TestCase(Project, "RestoreSources")]
    [TestCase(Project, "RestorePackagesPath")]
    [TestCase(Project, "restoreadditionalprojectsources")]
    [TestCase(Project, "ImportDirectoryPackagesProps")]
    [TestCase(Project, "DirectoryPackagesPropsPath")]
    [TestCase(Project, "DirectoryBuildPropsPath")]
    [TestCase(Project, "DirectoryBuildTargetsPath")]
    [TestCase(Project, "CustomBeforeMicrosoftCommonTargets")]
    [TestCase(Project, "CustomAfterMicrosoftCommonProps")]
    [TestCase(Project, "CentralPackageTransitivePinningEnabled")]
    [TestCase(BuildPropsPath, "ImportDirectoryBuildTargets")]
    [TestCase(PackageListPath, "RestoreSources")]
    public void APropertyThatSteersTheRestore_IsNamed(string path, string name)
    {
        PlantAGoodTree();
        Plant(path, BuildFile(path, $"<PropertyGroup><{name}>x</{name}></PropertyGroup>"));

        Assert.That(FindProblems(_base), Is.EqualTo(new[] { $"{path}: sets {name}, which steers the restore" }));
    }

    /// <summary>An item only the list may hold is named in any other file.</summary>
    [Test]
    [TestCase(Project, "PackageVersion")]
    [TestCase(Project, "GlobalPackageReference")]
    [TestCase(Project, "PackageDownload")]
    [TestCase(BuildPropsPath, "packageversion")]
    public void AListItemElsewhere_IsNamed(string path, string item)
    {
        PlantAGoodTree();
        Plant(path, BuildFile(path, $"<ItemGroup><{item} Include=\"NUnit\" Version=\"[4.3.2]\" /></ItemGroup>"));

        Assert.That(FindProblems(_base),
            Is.EqualTo(new[] { $"{path}: a {item} item outside Directory.Packages.props" }));
    }

    /// <summary>A package reference that sets its own version, as an attribute or a child, is named.</summary>
    [Test]
    [TestCase("<PackageReference Include=\"Other\" Version=\"1.0.0\" />", "Version")]
    [TestCase("<PackageReference Include=\"Other\" VersionOverride=\"1.0.0\" />", "VersionOverride")]
    [TestCase("<PackageReference Include=\"Other\"><Version>1.0.0</Version></PackageReference>", "Version")]
    [TestCase("<PackageReference Include=\"Other\"><versionoverride>1</versionoverride></PackageReference>",
        "versionoverride")]
    public void APackageReferenceWithAVersion_IsNamed(string reference, string name)
    {
        PlantAGoodTree();
        Plant(Project, ProjectFile($"<ItemGroup>{reference}</ItemGroup>"));

        Assert.That(FindProblems(_base),
            Is.EqualTo(new[] { $"{Project}: the PackageReference Other sets {name}" }));
    }

    /// <summary>A PackageVersion property, the version a project would pack as, is no list item and passes.</summary>
    [Test]
    public void APackageVersionProperty_Passes()
    {
        PlantAGoodTree();
        Plant(Project, ProjectFile("<PropertyGroup><PackageVersion>1.0.0</PackageVersion></PropertyGroup>"));

        Assert.That(FindProblems(_base), Is.Empty);
    }

    /// <summary>Each fault of the tree's build files: which exist, the NuGet config, and what each holds.</summary>
    private static List<string> FindProblems(string root)
    {
        var walk = BuildFileWalk.Of(root);

        return walk.FindProblems()
            .Concat(walk.NuGetConfigsAtRoot.SelectMany(path => NuGetConfigCheck.ProblemsOf(root, path)))
            .Concat(walk.AllowedBuildFiles.SelectMany(path => BuildFileContentCheck.ProblemsOf(root, path)))
            .ToList();
    }

    /// <summary>Plants the root's three files and two projects, each as the rules want it.</summary>
    private void PlantAGoodTree()
    {
        Plant("nuget.config", NuGetConfig());
        Plant(BuildPropsPath, PropsFile("<PropertyGroup><Nullable>enable</Nullable></PropertyGroup>"));
        Plant(PackageListPath, PackageList());
        Plant(Project, ProjectFile());
        Plant("src/Nagwag.Web/Nagwag.Web.csproj", ProjectFile(sdk: "Microsoft.NET.Sdk.Web"));
    }

    /// <summary>
    /// A NuGet config from short specs: the sources as words, "clear" or a feed's key, and the mapping as words,
    /// "clear" or a key with its patterns, as "framework=LouisAgent.*".
    /// </summary>
    private static string NuGetConfig(
        string sources = "clear nuget framework",
        string mapping = "clear framework=LouisAgent.* nuget=*",
        string more = "")
    {
        string sourceEntries = string.Concat(sources.Split(' ').Select(word => word == "clear"
            ? "<clear />"
            : $"<add key=\"{word}\" value=\"https://{word}.test/v3/index.json\" />"));
        string mappingEntries = string.Concat(mapping.Split(' ').Select(MappingEntry));

        return $"""
                <?xml version="1.0" encoding="utf-8"?>
                <configuration>
                  <packageSources>{sourceEntries}</packageSources>
                  <packageSourceCredentials>
                    <framework><add key="Username" value="%GITHUB_PACKAGES_USERNAME%" /></framework>
                  </packageSourceCredentials>
                  <packageSourceMapping>{mappingEntries}</packageSourceMapping>
                  {more}
                </configuration>
                """;
    }

    /// <summary>One mapping entry from its word: a clear, or a feed's key with the patterns it serves.</summary>
    private static string MappingEntry(string word)
    {
        if (word == "clear")
            return "<clear />";

        string[] keyAndPatterns = word.Split('=');
        string packages = string.Concat(keyAndPatterns[1].Split(',')
            .Select(pattern => $"<package pattern=\"{pattern}\" />"));
        return $"<packageSource key=\"{keyAndPatterns[0]}\">{packages}</packageSource>";
    }

    /// <summary>The package list with its two switches, either left out when null, and anything more.</summary>
    private static string PackageList(string? managed = "true", string? overrides = "false", string more = "")
    {
        string managing = managed is null
            ? ""
            : $"<ManagePackageVersionsCentrally>{managed}</ManagePackageVersionsCentrally>";
        string overriding = overrides is null
            ? ""
            : $"<CentralPackageVersionOverrideEnabled>{overrides}</CentralPackageVersionOverrideEnabled>";

        return $"""
                <Project>
                  <PropertyGroup>{managing}{overriding}</PropertyGroup>
                  <ItemGroup><PackageVersion Include="NUnit" Version="4.3.2" /></ItemGroup>
                  {more}
                </Project>
                """;
    }

    /// <summary>The MSBuild file at this path with this body added: the list, a project or a props file.</summary>
    private static string BuildFile(string path, string body) => Path.GetExtension(path) switch
    {
        _ when path == PackageListPath => PackageList(more: body),
        ".csproj" => ProjectFile(body),
        _ => PropsFile(body)
    };

    /// <summary>A project on this SDK that takes one package by its name alone, with this body added.</summary>
    private static string ProjectFile(string body = "", string sdk = "Microsoft.NET.Sdk") =>
        $"""
         <Project Sdk="{sdk}">
           {body}
           <ItemGroup><PackageReference Include="NUnit" /></ItemGroup>
         </Project>
         """;

    /// <summary>A shared props file with this body, which MSBuild reads before each project.</summary>
    private static string PropsFile(string body) => $"<Project>{body}</Project>";

    /// <summary>Writes a file with this text, and its folder, into the planted tree.</summary>
    private void Plant(string relativePath, string text)
    {
        string path = Path.Combine(_base, relativePath);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, text);
    }
}

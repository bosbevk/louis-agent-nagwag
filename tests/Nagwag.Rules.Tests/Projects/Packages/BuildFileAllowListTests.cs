using static Nagwag.Rules.Tests.Projects.Packages.PackagesTests;

namespace Nagwag.Rules.Tests.Projects.Packages;

/// <summary>
/// Holds each build file to the few elements, items, attributes and properties Nagwag's own files use, its usings to
/// NUnit's, every project reference to one of our projects in src/ or tests/, and the repository to no committed
/// binary.
/// </summary>
public sealed class BuildFileAllowListTests
{
    private const string Item = "ProjectReference";
    private const string NotOurs = "is not a project in src/ or tests/";
    private const string HardwareTool = "hardware/eye/tools/checker/check.csproj";
    private const string BenchCli = "src/Nagwag.Bench.Cli/Nagwag.Bench.Cli.csproj";
    private const string IntegrationTests = "tests/A.IntegrationTests/A.IntegrationTests.csproj";
    private const string Runner = "EnableNUnitRunner";

    private string _base = "";

    /// <summary>A temporary folder for a planted tree, taken away after each test.</summary>
    [SetUp]
    public void MakeTheBase() => _base = TemporaryFolder.Make();

    /// <summary>Takes the planted tree away, when a test made one.</summary>
    [TearDown]
    public void DeleteTheBase() => TemporaryFolder.Remove(_base);

    /// <summary>Every element, item, attribute and property the allow-list holds, where it holds it, passes.</summary>
    [Test]
    public void EverythingTheAllowListHolds_Passes()
    {
        PlantAGoodTree();
        Plant(BuildPropsPath, PropsFile(
            """
            <PropertyGroup>
              <TargetFramework>net11.0</TargetFramework><Nullable>enable</Nullable>
              <ImplicitUsings>enable</ImplicitUsings><IsPackable>false</IsPackable>
              <Authors>A</Authors><Company>C</Company><Copyright>(c)</Copyright>
              <RepositoryUrl>u</RepositoryUrl><RepositoryType>git</RepositoryType>
            </PropertyGroup>
            """));
        Plant(Project, ProjectFile(
            """
            <PropertyGroup>
              <OutputType>Exe</OutputType><RootNamespace>Nagwag.A</RootNamespace>
              <IsTestProject>false</IsTestProject><AllowUnsafeBlocks>true</AllowUnsafeBlocks>
              <GenerateEmbeddedFilesManifest>true</GenerateEmbeddedFilesManifest>
            </PropertyGroup>
            <ItemGroup>
              <projectreference include="../Nagwag.Web/Nagwag.Web.csproj" />
              <Using Include="NUnit.Framework" /><InternalsVisibleTo Include="Nagwag.A.Tests" />
              <None Update="Pictures\*.jpg" CopyToOutputDirectory="PreserveNewest" />
              <EmbeddedResource Include="agents\**\*.md" />
            </ItemGroup>
            """));

        Assert.That(FindProblems(_base), Is.Empty);
    }

    /// <summary>An element other than a property group or an item group is named, and not read further.</summary>
    [Test]
    [TestCase(Project, "<UsingTask TaskName=\"RemoveDuplicates\" Override=\"true\" AssemblyFile=\"x.dll\" />",
        "UsingTask")]
    [TestCase(Project, "<ItemDefinitionGroup><PackageReference PrivateAssets=\"all\" /></ItemDefinitionGroup>",
        "ItemDefinitionGroup")]
    [TestCase(PackageListPath,
        "<Choose><When Condition=\"false\"><PropertyGroup><X>true</X></PropertyGroup></When></Choose>", "Choose")]
    [TestCase(BuildPropsPath, "<ProjectExtensions><X /></ProjectExtensions>", "ProjectExtensions")]
    public void AnElementOutsideTheAllowList_IsNamed(string path, string body, string element)
    {
        PlantAGoodTree();
        Plant(path, BuildFile(path, body));

        Assert.That(FindProblems(_base), Is.EqualTo(new[] { $"{path}: the element <{element}> is not allowed" }));
    }

    /// <summary>A root other than a Project, or a Project with any attribute but its SDK, is named.</summary>
    [Test]
    [TestCase("<Other />", "the element <Other> is not allowed")]
    [TestCase("<Project ToolsVersion=\"15.0\" />", "the attribute ToolsVersion on <Project> is not allowed")]
    [TestCase("<Project xmlns=\"http://schemas.microsoft.com/developer/msbuild/2003\" />",
        "the attribute xmlns on <Project> is not allowed")]
    public void ARootOutsideTheAllowList_IsNamed(string text, string fault)
    {
        PlantAGoodTree();
        Plant(BuildPropsPath, text);

        Assert.That(FindProblems(_base), Is.EqualTo(new[] { $"{BuildPropsPath}: {fault}" }));
    }

    /// <summary>A property the allow-list doesn't hold is named in any build file, whatever its case.</summary>
    [Test]
    [TestCase(Project, "PreBuildEvent")]
    [TestCase(Project, "PostBuildEvent")]
    [TestCase(Project, "CscToolPath")]
    [TestCase(Project, "BaseIntermediateOutputPath")]
    [TestCase(Project, "PackageVersion")]
    [TestCase(Project, "GenerateUserSecretsAttribute")]
    [TestCase(Project, "EmbeddedFilesManifestFileName")]
    [TestCase(BuildPropsPath, "prebuildevent")]
    [TestCase(PackageListPath, "TreatWarningsAsErrors")]
    public void APropertyOutsideTheAllowList_IsNamed(string path, string name)
    {
        PlantAGoodTree();
        Plant(path, BuildFile(path, $"<PropertyGroup><{name}>x</{name}></PropertyGroup>"));

        Assert.That(FindProblems(_base), Is.EqualTo(new[] { $"{path}: the property {name} is not allowed" }));
    }

    /// <summary>The bench's command line may have an icon of its own, and files that only a publish copies.</summary>
    [Test]
    public void TheBenchsIcon_AndItsPublishedFiles_Pass()
    {
        PlantAGoodTree();
        Plant(BenchCli, ProjectFile(
            """
            <PropertyGroup><ApplicationIcon>app.ico</ApplicationIcon></PropertyGroup>
            <ItemGroup><None Update="appsettings.json" CopyToPublishDirectory="PreserveNewest" /></ItemGroup>
            """));

        Assert.That(FindProblems(_base), Is.Empty);
    }

    /// <summary>An icon that isn't the bench's own, or isn't an icon inside its project, is named.</summary>
    [Test]
    [TestCase(BenchCli, "../other.ico")]
    [TestCase(BenchCli, "app.png")]
    [TestCase("src/A/A.csproj", "app.ico")]
    public void AnIconElsewhere_IsNamed(string path, string icon)
    {
        PlantAGoodTree();
        Plant(path, BuildFile(path, $"<PropertyGroup><ApplicationIcon>{icon}</ApplicationIcon></PropertyGroup>"));

        Assert.That(FindProblems(_base), Is.EqualTo(new[]
        {
            $"{path}: the ApplicationIcon {icon} is not allowed, only an .ico inside Nagwag.Bench.Cli"
        }));
    }

    /// <summary>A tool under hardware/, such as the housing's checker, may also say how it builds and runs.</summary>
    [Test]
    public void AHardwareToolsOwnProperties_Pass()
    {
        PlantAGoodTree();
        Plant(HardwareTool, ProjectFile(
            """
            <PropertyGroup>
              <TargetFramework>net11.0-windows</TargetFramework><UseWPF>true</UseWPF>
              <ServerGarbageCollection>false</ServerGarbageCollection><Optimize>true</Optimize>
            </PropertyGroup>
            """));

        Assert.That(FindProblems(_base), Is.Empty);
    }

    /// <summary>
    /// A hardware tool's own properties are named in any other project, and a tool under hardware/ is still held to
    /// the allow-list for everything else, such as a property that steers a restore.
    /// </summary>
    [Test]
    [TestCase(Project, "ServerGarbageCollection")]
    [TestCase(Project, "Optimize")]
    [TestCase(Project, "usewpf")]
    [TestCase("docs/hardware/Tool/Tool.csproj", "Optimize")]
    [TestCase(HardwareTool, "RestoreSources")]
    [TestCase(HardwareTool, "PreBuildEvent")]
    public void AHardwareToolsPropertyElsewhere_OrAnotherInAHardwareTool_IsNamed(string path, string name)
    {
        PlantAGoodTree();
        Plant(path, ProjectFile($"<PropertyGroup><{name}>x</{name}></PropertyGroup>"));

        Assert.That(FindProblems(_base), Is.EqualTo(new[] { $"{path}: the property {name} is not allowed" }));
    }

    /// <summary>An integration test project may run its tests itself, as a program with NUnit's own runner.</summary>
    [Test]
    public void AnIntegrationTestProjectsOwnRunner_Passes()
    {
        PlantAGoodTree();
        Plant(IntegrationTests, TestProjectSetting(IntegrationTests, Runner));

        Assert.That(FindProblems(_base), Is.Empty);
    }

    /// <summary>
    /// NUnit's runner is named in every other build file: the one every project shares, a unit test project, one in
    /// src/ whatever its name, and one with a longer ending.
    /// </summary>
    [Test]
    [TestCase(BuildPropsPath, Runner)]
    [TestCase("tests/A.Tests/A.Tests.csproj", Runner)]
    [TestCase("tests/A.Tests/A.Tests.csproj", "enablenunitrunner")]
    [TestCase("src/A/A.csproj", Runner)]
    [TestCase("src/A.IntegrationTests/A.IntegrationTests.csproj", Runner)]
    [TestCase("tests/A.IntegrationTests.Testing/A.IntegrationTests.Testing.csproj", Runner)]
    public void TheRunnerAnywhereElse_IsNamed(string path, string name)
    {
        PlantAGoodTree();
        Plant(path, TestProjectSetting(path, name));

        Assert.That(FindProblems(_base), Is.EqualTo(new[] { $"{path}: the property {name} is not allowed" }));
    }

    /// <summary>A project that takes no test SDK is no test project, so the runner is named in it too.</summary>
    [Test]
    public void TheRunnerWithoutTheTestSdk_IsNamed()
    {
        PlantAGoodTree();
        Plant(IntegrationTests, ProjectFile($"<PropertyGroup><{Runner}>true</{Runner}></PropertyGroup>"));

        Assert.That(FindProblems(_base),
            Is.EqualTo(new[] { $"{IntegrationTests}: the property {Runner} is not allowed" }));
    }

    /// <summary>
    /// The switch that takes dotnet test off VSTest is named in every build file, an integration test project's too.
    /// </summary>
    [Test]
    [TestCase(BuildPropsPath)]
    [TestCase("tests/A.Tests/A.Tests.csproj")]
    [TestCase("src/A/A.csproj")]
    [TestCase(IntegrationTests)]
    public void TheSwitchOffVSTest_IsNamedEverywhere(string path)
    {
        PlantAGoodTree();
        Plant(path, TestProjectSetting(path, "TestingPlatformDotnetTestSupport"));

        Assert.That(FindProblems(_base),
            Is.EqualTo(new[] { $"{path}: the property TestingPlatformDotnetTestSupport is not allowed" }));
    }

    /// <summary>An item the allow-list doesn't hold in that file is named, and not read further.</summary>
    [Test]
    [TestCase(Project, "<Reference Include=\"lib/x.dll\" />", "Reference")]
    [TestCase(Project, "<Reference Include=\"X\"><HintPath>lib/x.dll</HintPath></Reference>", "Reference")]
    [TestCase(Project, "<Analyzer Include=\"x.dll\" />", "Analyzer")]
    [TestCase(Project, "<Content Include=\"x.md\" />", "Content")]
    [TestCase(PackageListPath, "<GlobalPackageReference Include=\"NUnit\" Version=\"@(V)\" />",
        "GlobalPackageReference")]
    [TestCase(BuildPropsPath, "<ProjectReference Include=\"src/Nagwag.A/Nagwag.A.csproj\" />", Item)]
    [TestCase(PackageListPath, "<projectreference Include=\"src/Nagwag.A/Nagwag.A.csproj\" />", "projectreference")]
    public void AnItemOutsideTheAllowList_IsNamed(string path, string item, string name)
    {
        PlantAGoodTree();
        Plant(path, BuildFile(path, $"<ItemGroup>{item}</ItemGroup>"));

        Assert.That(FindProblems(_base), Is.EqualTo(new[] { $"{path}: the item {name} is not allowed" }));
    }

    /// <summary>An attribute the allow-list doesn't hold on a group, an item or a property is named.</summary>
    [Test]
    [TestCase(Project, "<ItemGroup><PackageReference Include=\"Other\" PrivateAssets=\"all\" /></ItemGroup>",
        "PrivateAssets", "PackageReference")]
    [TestCase(Project, "<ItemGroup Label=\"x\"><Using Include=\"NUnit.Framework\" /></ItemGroup>", "Label",
        "ItemGroup")]
    [TestCase(Project, "<ItemGroup><Using Include=\"NUnit.Framework\" Alias=\"Y\" /></ItemGroup>", "Alias", "Using")]
    [TestCase(Project, "<ItemGroup><None Update=\"x.txt\" Link=\"y.txt\" /></ItemGroup>", "Link", "None")]
    [TestCase(Project, "<ItemGroup><None Include=\"x\" /></ItemGroup>", "Include", "None")]
    [TestCase(Project, "<ItemGroup><EmbeddedResource Update=\"x.md\" /></ItemGroup>", "Update", "EmbeddedResource")]
    [TestCase(Project, "<ItemGroup><EmbeddedResource Include=\"x.md\" LogicalName=\"y\" /></ItemGroup>", "LogicalName",
        "EmbeddedResource")]
    [TestCase(PackageListPath, "<ItemGroup><PackageVersion Update=\"%(Name)\" Version=\"1.0.0\" /></ItemGroup>",
        "Update", "PackageVersion")]
    [TestCase(BuildPropsPath, "<PropertyGroup><Nullable Label=\"x\">enable</Nullable></PropertyGroup>", "Label",
        "Nullable")]
    public void AnAttributeOutsideTheAllowList_IsNamed(string path, string body, string attribute, string element)
    {
        PlantAGoodTree();
        Plant(path, BuildFile(path, body));

        Assert.That(FindProblems(_base),
            Is.EqualTo(new[] { $"{path}: the attribute {attribute} on <{element}> is not allowed" }));
    }

    /// <summary>An element inside an item or a property is named, a version set as a child among them.</summary>
    [Test]
    [TestCase(Project,
        "<ItemGroup><PackageReference Include=\"O\"><PrivateAssets>a</PrivateAssets></PackageReference></ItemGroup>",
        "the item PackageReference holds the element <PrivateAssets>")]
    [TestCase(Project, "<ItemGroup><PackageReference Include=\"O\"><Version>1</Version></PackageReference></ItemGroup>",
        "the item PackageReference holds the element <Version>")]
    [TestCase(Project,
        "<ItemGroup><Using Include=\"NUnit.Framework\"><versionoverride>1</versionoverride></Using></ItemGroup>",
        "the item Using holds the element <versionoverride>")]
    [TestCase(PackageListPath,
        "<ItemGroup><PackageVersion Include=\"NUnit\"><version>$(V)</version></PackageVersion></ItemGroup>",
        "the item PackageVersion holds the element <version>")]
    [TestCase(BuildPropsPath, "<PropertyGroup><Nullable><X /></Nullable></PropertyGroup>",
        "the property Nullable holds the element <X>")]
    public void AnElementInsideAnItemOrAProperty_IsNamed(string path, string body, string fault)
    {
        PlantAGoodTree();
        Plant(path, BuildFile(path, body));

        Assert.That(FindProblems(_base), Is.EqualTo(new[] { $"{path}: {fault}" }));
    }

    /// <summary>
    /// A using a build file gives a whole project is named unless it is NUnit's, part by part, in every build file and
    /// whatever the item's case, one read from a property too.
    /// </summary>
    [Test]
    [TestCase(Project, "<Using Include=\"System.Device.Pwm\" />", "Using System.Device.Pwm")]
    [TestCase(Project, "<Using Include=\"NUnit.Framework; System.IO.Ports\" />", "Using System.IO.Ports")]
    [TestCase(BuildPropsPath, "<Using Include=\"System.Device.Gpio\" />", "Using System.Device.Gpio")]
    [TestCase(Project, "<using include=\"Nagwag.A.B\" />", "using Nagwag.A.B")]
    [TestCase(Project, "<Using Include=\"$(Namespace)\" />", "Using $(Namespace)")]
    public void AUsingOtherThanNUnits_IsNamed(string path, string item, string named)
    {
        PlantAGoodTree();
        Plant(path, BuildFile(path, $"<ItemGroup>{item}</ItemGroup>"));

        Assert.That(FindProblems(_base), Is.EqualTo(new[] { $"{path}: the {named} is not NUnit.Framework" }));
    }

    /// <summary>A condition is named in every build file, not only in the list.</summary>
    [Test]
    [TestCase(Project, "<ItemGroup><PackageReference Include=\"O\" Condition=\"true\" /></ItemGroup>",
        "PackageReference")]
    [TestCase(BuildPropsPath, "<PropertyGroup><Nullable Condition=\"true\">enable</Nullable></PropertyGroup>",
        "Nullable")]
    public void AConditionOutsideTheList_IsNamed(string path, string body, string element)
    {
        PlantAGoodTree();
        Plant(path, BuildFile(path, body));

        Assert.That(FindProblems(_base), Is.EqualTo(new[] { $"{path}: a Condition on <{element}>" }));
    }

    /// <summary>A binary file is named wherever the walk finds it, whatever the case of its ending.</summary>
    [Test]
    [TestCase("lib/x.dll")]
    [TestCase("tools/X.EXE")]
    [TestCase("src/Nagwag.A/runtimes/libx.so")]
    [TestCase("libx.Dylib")]
    [TestCase("packages/X.1.0.0.nupkg")]
    [TestCase("X.1.0.0.SNUPKG")]
    [TestCase("src/Windows.winmd")]
    public void ABinary_IsNamed(string path)
    {
        PlantAGoodTree();
        Plant(path, "");

        Assert.That(FindProblems(_base), Is.EqualTo(new[] { $"{path}: a binary file" }));
    }

    /// <summary>A file that only mentions a binary's ending, or a binary where the walk never goes, passes.</summary>
    [Test]
    [TestCase("docs/x.dll.md")]
    [TestCase("src/Nagwag.A/dll.cs")]
    [TestCase("src/Nagwag.A/bin/Debug/Nagwag.A.dll")]
    [TestCase("src/Nagwag.A/obj/Nagwag.A.exe")]
    public void AFileThatIsNoBinaryOrIsOutsideTheWalk_Passes(string path)
    {
        PlantAGoodTree();
        Plant(path, "");

        Assert.That(FindProblems(_base), Is.Empty);
    }

    /// <summary>References from src/ to src/ and from tests/ to src/, by either slash, pass.</summary>
    [Test]
    public void AReferenceToOneOfOurProjects_Passes()
    {
        PlantAGoodTree();
        Plant("src/Nagwag.B/Nagwag.B.csproj", References("..\\Nagwag.A\\Nagwag.A.csproj"));
        Plant("tests/Nagwag.A.Tests/Nagwag.A.Tests.csproj",
            References("..\\..\\src\\Nagwag.A\\Nagwag.A.csproj; ../../src/Nagwag.Web/Nagwag.Web.csproj"));

        Assert.That(FindProblems(_base), Is.Empty);
    }

    /// <summary>A reference to a project the walk doesn't list in src/ or tests/ is named, part by part.</summary>
    [Test]
    [TestCase("../../../outside/Outside.csproj", "../../../outside/Outside.csproj")]
    [TestCase("../Nagwag.Missing/Nagwag.Missing.csproj", "../Nagwag.Missing/Nagwag.Missing.csproj")]
    [TestCase("../A/A.csproj;../../../o/O.csproj", "../../../o/O.csproj")]
    [TestCase("../../docs/D/D.csproj", "../../docs/D/D.csproj")]
    [TestCase("../nagwag.web/Nagwag.Web.csproj", "../nagwag.web/Nagwag.Web.csproj")]
    public void AReferenceOutsideOurProjects_IsNamed(string include, string named)
    {
        PlantAGoodTree();
        Plant("src/A/A.csproj", ProjectFile());
        Plant("docs/D/D.csproj", ProjectFile());
        Plant(Project, References(include));

        Assert.That(FindProblems(_base), Is.EqualTo(new[] { $"{Project}: the {Item} {named} {NotOurs}" }));
    }

    /// <summary>A reference written in lower case is read like any other.</summary>
    [Test]
    public void AReferenceInLowerCase_IsNamed()
    {
        PlantAGoodTree();
        Plant(Project, References("../../../o/O.csproj", "projectreference"));

        Assert.That(FindProblems(_base),
            Is.EqualTo(new[] { $"{Project}: the projectreference ../../../o/O.csproj {NotOurs}" }));
    }

    /// <summary>A reference into another checkout below src/, which the walk skips, is named.</summary>
    [Test]
    public void AReferenceIntoAnotherCheckout_IsNamed()
    {
        PlantAGoodTree();
        Directory.CreateDirectory(Path.Combine(_base, "src/Nagwag.Clone/.git"));
        Plant("src/Nagwag.Clone/Nagwag.Clone.csproj", ProjectFile());
        Plant(Project, References("../Nagwag.Clone/Nagwag.Clone.csproj"));

        Assert.That(FindProblems(_base),
            Is.EqualTo(new[] { $"{Project}: the {Item} ../Nagwag.Clone/Nagwag.Clone.csproj {NotOurs}" }));
    }

    /// <summary>A reference that reads a property, an item or metadata, or holds a wildcard, is named unread.</summary>
    [Test]
    [TestCase("$(Root)/X.csproj")]
    [TestCase("@(Projects)")]
    [TestCase("%(Identity)")]
    [TestCase("../*/A.csproj")]
    [TestCase("../A/A?.csproj")]
    public void AnUnreadableReference_IsNamed(string include)
    {
        PlantAGoodTree();
        Plant(Project, References(include));

        Assert.That(FindProblems(_base), Is.EqualTo(new[] { $"{Project}: the {Item} {include} can't be read" }));
    }

    /// <summary>
    /// A file built into a program is named unless it is Markdown inside its own project, so no key ends up in a DLL.
    /// The good one listed beside it isn't named.
    /// </summary>
    [Test]
    [TestCase("$(Docs)x.md")]
    [TestCase("@(Docs)x.md")]
    [TestCase("%(Docs)x.md")]
    [TestCase("C:\\keys\\x.md")]
    [TestCase("C:x.md")]
    [TestCase("\\keys\\x.md")]
    [TestCase("/keys/x.md")]
    [TestCase("../x.md")]
    [TestCase("agents\\..\\..\\x.md")]
    [TestCase("%2e%2e/x.md")]
    [TestCase("agents/key.pem")]
    [TestCase("agents/**/*")]
    public void AnEmbeddedFileOtherThanTheProjectsMarkdown_IsNamed(string file)
    {
        PlantAGoodTree();
        Plant(Project, ProjectFile($"<ItemGroup><EmbeddedResource Include=\"agents/a.md; {file}\" /></ItemGroup>"));

        Assert.That(FindProblems(_base),
            Is.EqualTo(new[]
            {
                $"{Project}: the EmbeddedResource {file} is not allowed, only a Markdown file inside its project"
            }));
    }

    /// <summary>The bench's command line may name its own store of secrets.</summary>
    [Test]
    public void TheBenchClisOwnSecrets_Pass()
    {
        PlantAGoodTree();
        Plant(BenchCli, Secrets(BenchCli, "nagwag-bench-cli"));

        Assert.That(FindProblems(_base), Is.Empty);
    }

    /// <summary>A store of secrets is named in any other file, and under any other name.</summary>
    [Test]
    [TestCase(Project, "nagwag-bench-cli")]
    [TestCase(BuildPropsPath, "nagwag-bench-cli")]
    [TestCase(BenchCli, "nagwag-other")]
    [TestCase(BenchCli, "$(Store)")]
    public void AnyOtherSecrets_AreNamed(string path, string store)
    {
        PlantAGoodTree();
        Plant(path, Secrets(path, store));

        Assert.That(FindProblems(_base),
            Is.EqualTo(new[]
            {
                $"{path}: the UserSecretsId {store} is not allowed, only nagwag-bench-cli in Nagwag.Bench.Cli"
            }));
    }

    /// <summary>The build file at this path, naming this store of secrets.</summary>
    private static string Secrets(string path, string store) =>
        BuildFile(path, $"<PropertyGroup><UserSecretsId>{store}</UserSecretsId></PropertyGroup>");

    /// <summary>The build file at this path, taking the test SDK and turning this property on.</summary>
    private static string TestProjectSetting(string path, string property) =>
        BuildFile(path,
            $"""
            <PropertyGroup><{property}>true</{property}></PropertyGroup>
            <ItemGroup><PackageReference Include="Microsoft.NET.Test.Sdk" /></ItemGroup>
            """);

    /// <summary>A project whose one project reference, by this item name, includes this.</summary>
    private static string References(string include, string item = Item) =>
        ProjectFile($"<ItemGroup><{item} Include=\"{include}\" /></ItemGroup>");

    /// <summary>Plants the good tree in this test's own folder.</summary>
    private void PlantAGoodTree() => PackagesTests.PlantAGoodTree(_base);

    /// <summary>Writes a file with this text, and its folder, into this test's own planted tree.</summary>
    private void Plant(string relativePath, string text) => PackagesTests.Plant(_base, relativePath, text);
}

using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Xml.Linq;
using Nagwag.Storage.Platform;

namespace Nagwag.Storage.Tests;

/// <summary>
/// The walls around the durable write: a writer is only made on Linux on the two machines Nagwag runs on, the port
/// stays internal, only the two friends see inside, and no shipping project can reach the fake.
/// </summary>
public sealed class WallsTests
{
    private const string Testing = "Nagwag.Storage.Testing";
    private const string Tests = "Nagwag.Storage.Tests";
    private const string Solution = "Nagwag.slnx";

    private static readonly string[] Friends = [Testing, Tests];
    private static readonly string[] BuildFileKinds = ["*.csproj", "*.props", "*.targets"];

    // The elements through which a build file brings another assembly in, or says what its own is called.
    private static readonly string[] ReachingElements =
        ["ProjectReference", "Reference", "PackageReference", "HintPath", "AssemblyName"];

    /// <summary>Linux on x86-64 or arm64 gets a writer.</summary>
    [TestCase(Architecture.X64)]
    [TestCase(Architecture.Arm64)]
    public void Linux_OnItsTwoMachines_GetsAWriter(Architecture architecture) =>
        Assert.That(DurableWriter.For(linux: true, architecture), Is.Not.Null);

    /// <summary>Anything else is refused, never given a weaker writer.</summary>
    [TestCase(false, Architecture.X64)]
    [TestCase(false, Architecture.Arm64)]
    [TestCase(true, Architecture.X86)]
    [TestCase(true, Architecture.Arm)]
    [TestCase(true, Architecture.RiscV64)]
    public void AnyOtherSystem_IsRefused(bool linux, Architecture architecture) =>
        Assert.Throws<PlatformNotSupportedException>(() => DurableWriter.For(linux, architecture));

    /// <summary>On Windows, the machine's own factory refuses.</summary>
    [Test]
    [Platform("Win", Reason = "This holds the refusal on the machine Rider runs on.")]
    public void Create_OnWindows_IsRefused() =>
        Assert.Throws<PlatformNotSupportedException>(() => DurableWriter.Create());

    /// <summary>On Linux, the machine's own factory gives a writer that replaces a real file.</summary>
    [Test]
    [Platform("Linux", Reason = "The writer Create gives runs on Linux only.")]
    public void Create_OnLinux_GivesAWorkingWriter()
    {
        var folder = Directory.CreateTempSubdirectory("nagwag-storage-").FullName;
        try
        {
            var target = Path.Combine(folder, "state.json");

            DurableWriter.Create().Replace(target, "new"u8);

            Assert.That(File.ReadAllText(target), Is.EqualTo("new"));
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    /// <summary>Nothing of the port, its Linux side or its handles is public.</summary>
    [Test]
    public void ThePort_IsNotPublic()
    {
        var platformTypes = typeof(DurableWriter).Assembly.GetTypes()
            .Where(type => type.Namespace == typeof(IStoragePlatform).Namespace && !type.IsNested);

        Assert.That(platformTypes.Where(type => type.IsPublic), Is.Empty);
    }

    /// <summary>
    /// A caller sees the writer with the stage a replace failed at, the private folder, and the failure of each, and
    /// nothing more.
    /// </summary>
    [Test]
    public void ThePublicSurface_IsTheWriterThePrivateFolderAndTheirFailures()
    {
        var publicTypes = typeof(DurableWriter).Assembly.GetExportedTypes().Select(type => type.Name);

        Assert.That(publicTypes, Is.EquivalentTo(new[]
        {
            "DurableWriter", "ReplaceStage", "ReplaceFailedException", "PrivateFolder", "FolderNotPrivateException"
        }));
    }

    /// <summary>The library's insides are open to its fake and its tests, and to nothing else.</summary>
    [Test]
    public void TheFriends_AreExactlyTheTwo()
    {
        var friends = typeof(DurableWriter).Assembly.GetCustomAttributes<InternalsVisibleToAttribute>()
            .Select(friend => friend.AssemblyName);

        Assert.That(friends, Is.EquivalentTo(Friends));
    }

    /// <summary>
    /// No build file that shapes what ships, a project's or one it imports, references the fake or its tests, or
    /// names an assembly as one of them.
    /// </summary>
    [Test]
    public void NothingInSrc_ReachesTheFake()
    {
        var root = RepositoryRoot();
        var source = Path.Combine(root, "src");
        var buildFiles = BuildFileKinds
            .SelectMany(kind => Directory.GetFiles(source, kind, SearchOption.AllDirectories))
            .Concat(BuildFileKinds.SelectMany(kind => Directory.GetFiles(root, kind)))
            .ToList();
        var reaches = buildFiles.SelectMany(file => FakeReaches(XDocument.Load(file)));

        Assert.Multiple(() =>
        {
            Assert.That(buildFiles, Is.Not.Empty);
            Assert.That(reaches, Is.Empty);
            Assert.That(Directory.GetDirectories(source, $"{Testing}*", SearchOption.AllDirectories), Is.Empty);
        });
    }

    /// <summary>Each way a build file could bring one of the two friends into what ships is caught.</summary>
    [TestCase("""<ItemGroup><ProjectReference Include="..\..\tests\Nagwag.Storage.Testing\x.csproj" /></ItemGroup>""")]
    [TestCase("""<ItemGroup><Reference Include="Nagwag.Storage.Testing" /></ItemGroup>""")]
    [TestCase("""<Reference Include="x"><HintPath>bin\Nagwag.Storage.Tests.dll</HintPath></Reference>""")]
    [TestCase("""<ItemGroup><PackageReference Include="Nagwag.Storage.Testing" /></ItemGroup>""")]
    [TestCase("""<PropertyGroup><AssemblyName>Nagwag.Storage.Testing</AssemblyName></PropertyGroup>""")]
    [TestCase("""<PropertyGroup><AssemblyName>Nagwag.Storage.Tests</AssemblyName></PropertyGroup>""")]
    public void AReachOfTheFake_IsCaught(string body) =>
        Assert.That(FakeReaches(XDocument.Parse($"<Project>{body}</Project>")), Is.Not.Empty);

    /// <summary>A build file that references only shipping projects reaches nothing.</summary>
    [Test]
    public void AShippingReference_ReachesNothing()
    {
        var project = XDocument.Parse(
            """<Project><ProjectReference Include="..\Nagwag.Storage\Nagwag.Storage.csproj" /></Project>""");

        Assert.That(FakeReaches(project), Is.Empty);
    }

    /// <summary>
    /// What a build file references or names its assembly as, wherever one of the two friends' names is in it.
    /// </summary>
    private static IEnumerable<string> FakeReaches(XDocument buildFile) =>
        buildFile.Descendants()
            .Where(element => ReachingElements.Contains(element.Name.LocalName))
            .SelectMany(element =>
                new[] { (string?)element.Attribute("Include"), element.HasElements ? null : element.Value })
            .OfType<string>()
            .Where(value => Friends.Any(friend => value.Contains(friend, StringComparison.OrdinalIgnoreCase)));

    /// <summary>The repository's root, the folder holding the solution, found by walking up from the tests.</summary>
    private static string RepositoryRoot()
    {
        var folder = new DirectoryInfo(TestContext.CurrentContext.TestDirectory);
        while (folder is not null && !File.Exists(Path.Combine(folder.FullName, Solution)))
        {
            folder = folder.Parent;
        }

        Assert.That(folder, Is.Not.Null, "The tests don't run inside the repository.");
        return folder!.FullName;
    }
}

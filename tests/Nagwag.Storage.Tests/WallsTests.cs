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
    private const string Solution = "Nagwag.slnx";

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

    /// <summary>The library's insides are open to its fake and its tests, and to nothing else.</summary>
    [Test]
    public void TheFriends_AreExactlyTheTwo()
    {
        var friends = typeof(DurableWriter).Assembly.GetCustomAttributes<InternalsVisibleToAttribute>()
            .Select(friend => friend.AssemblyName);

        Assert.That(friends, Is.EquivalentTo(new[] { Testing, "Nagwag.Storage.Tests" }));
    }

    /// <summary>No project that ships references the fake, or takes its name.</summary>
    [Test]
    public void NothingInSrc_ReachesTheFake()
    {
        var source = Path.Combine(RepositoryRoot(), "src");
        var projects = Directory.GetFiles(source, "*.csproj", SearchOption.AllDirectories);
        var references = projects.SelectMany(ProjectReferences).ToList();

        Assert.Multiple(() =>
        {
            Assert.That(references, Is.Not.Empty);
            Assert.That(references.Where(reference => reference.Contains(Testing)), Is.Empty);
            Assert.That(Directory.GetDirectories(source, $"{Testing}*", SearchOption.AllDirectories), Is.Empty);
        });
    }

    // Each project file names what it references in a ProjectReference's Include.
    private static IEnumerable<string> ProjectReferences(string project) =>
        XDocument.Load(project).Descendants("ProjectReference")
            .Select(reference => (string?)reference.Attribute("Include") ?? "");

    // The repository's root is the folder that holds the solution, found by walking up from where the tests run.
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

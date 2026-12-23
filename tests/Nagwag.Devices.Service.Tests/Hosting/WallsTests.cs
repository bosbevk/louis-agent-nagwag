using System.Reflection;
using System.Runtime.CompilerServices;
using System.Xml.Linq;
using Nagwag.Devices.Service.Hosting;

namespace Nagwag.Devices.Service.Tests.Hosting;

/// <summary>
/// The walls around what the service lets its tests see: its insides are open to its two test projects and the
/// library that holds the pretend Eye, and no shipping project or test program can pass itself off as one of them.
/// </summary>
public sealed class WallsTests
{
    private const string Tests = "Nagwag.Devices.Service.Tests";
    private const string IntegrationTests = "Nagwag.Devices.Service.IntegrationTests";
    private const string BenchTesting = "Nagwag.Bench.Testing";
    private const string Solution = "Nagwag.slnx";

    /// <summary>
    /// The tests' own programs that reach the service: the one that fails on purpose, and the one a person starts to
    /// play the evals.
    /// </summary>
    private static readonly string[] TestPrograms = ["Nagwag.Devices.Service.FailingHost", "Nagwag.Bench.Checks"];

    private static readonly string[] Friends = [Tests, IntegrationTests, BenchTesting];
    private static readonly string[] BuildFileKinds = ["*.csproj", "*.props", "*.targets"];

    /// <summary>The service's insides are open to its three friends alone.</summary>
    [Test]
    public void TheFriends_AreExactlyTheThree()
    {
        var friends = typeof(DeviceHost).Assembly.GetCustomAttributes<InternalsVisibleToAttribute>()
            .Select(friend => friend.AssemblyName);

        Assert.That(friends, Is.EquivalentTo(Friends));
    }

    /// <summary>
    /// No project in src, and none of the tests' own programs that reach the service, is called one of the friends:
    /// neither by its project file's name nor by an assembly name it sets.
    /// </summary>
    [Test]
    public void NoOtherProject_TakesAFriendsName()
    {
        var root = RepositoryRoot();
        var buildFiles = BuildFileKinds
            .SelectMany(kind => Directory.GetFiles(Path.Combine(root, "src"), kind, SearchOption.AllDirectories))
            .Concat(BuildFileKinds.SelectMany(kind => Directory.GetFiles(root, kind)))
            .Concat(TestPrograms.SelectMany(program =>
                Directory.GetFiles(Path.Combine(root, "tests", program), "*.csproj")))
            .ToList();
        var taken = buildFiles.SelectMany(file => Takes(file, XDocument.Load(file)));

        Assert.Multiple(() =>
        {
            Assert.That(buildFiles.Select(Path.GetFileNameWithoutExtension), Is.SupersetOf(TestPrograms));
            Assert.That(taken, Is.Empty);
        });
    }

    /// <summary>Each way a build file could take a friend's name as its assembly's is caught.</summary>
    [TestCase("""<PropertyGroup><AssemblyName>Nagwag.Devices.Service.Tests</AssemblyName></PropertyGroup>""")]
    [TestCase(
        """<PropertyGroup><AssemblyName>Nagwag.Devices.Service.IntegrationTests</AssemblyName></PropertyGroup>""")]
    [TestCase("""<PropertyGroup><AssemblyName>Nagwag.Bench.Testing</AssemblyName></PropertyGroup>""")]
    public void ANameTaken_IsCaught(string body) =>
        Assert.That(Takes("Nagwag.Anything.csproj", XDocument.Parse($"<Project>{body}</Project>")), Is.Not.Empty);

    /// <summary>A project file with its own name and its own assembly name takes none of theirs.</summary>
    [Test]
    public void AnOwnName_TakesNone()
    {
        var project =
            XDocument.Parse(
                "<Project><PropertyGroup><AssemblyName>Nagwag.Other</AssemblyName></PropertyGroup></Project>");

        Assert.That(Takes("Nagwag.Other.csproj", project), Is.Empty);
    }

    /// <summary>
    /// The friend's name this build file's assembly would carry: from the project file's own name, which an assembly
    /// takes unless one is set, or from the one set.
    /// </summary>
    private static IEnumerable<string> Takes(string file, XDocument buildFile)
    {
        var set = buildFile.Descendants()
            .Where(element => element.Name.LocalName == "AssemblyName" && !element.HasElements)
            .Select(element => element.Value);
        return set.Append(Path.GetFileNameWithoutExtension(file))
            .Where(name => Friends.Contains(name, StringComparer.OrdinalIgnoreCase));
    }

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

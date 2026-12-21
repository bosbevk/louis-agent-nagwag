using System.Xml.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Nagwag.Rules.Tests.Layout;
using Nagwag.Rules.Tests.Projects.Packages;

namespace Nagwag.Rules.Tests.Projects;

/// <summary>
/// Keeps the libraries that reach a board's pins and ports in one place each: only the drivers' project takes
/// System.Device.Gpio or System.IO.Ports, and only the presence adapter's folder for each, or its tests' mirror of it,
/// names the library in code.
/// </summary>
public sealed class HardwareLibrariesTests
{
    /// <summary>The one project that may take the libraries.</summary>
    private const string DriversProject = "src/Nagwag.Devices.Drivers/Nagwag.Devices.Drivers.csproj";

    /// <summary>The drivers' folder, where each library's adapter lives.</summary>
    private const string DriversFolder = "src/Nagwag.Devices.Drivers";

    /// <summary>The drivers' tests' folder, which mirrors it.</summary>
    private const string DriversTestsFolder = "tests/Nagwag.Devices.Drivers.Tests";

    /// <summary>The item by which a build file takes a package.</summary>
    private const string PackageReference = "PackageReference";

    /// <summary>Each library, with the folder of the drivers where its adapter lives.</summary>
    private static readonly HardwareLibrary[] Libraries =
    [
        new("System.Device.Gpio", "Presence/Hardware/Gpio"),
        new("System.IO.Ports", "Presence/Hardware/Serial")
    ];

    private string _base = "";

    /// <summary>A temporary folder for a planted tree, taken away after each test.</summary>
    [SetUp]
    public void MakeTheBase() => _base = TemporaryFolder.Make();

    /// <summary>Takes the planted tree away, when a test made one.</summary>
    [TearDown]
    public void DeleteTheBase() => TemporaryFolder.Remove(_base);

    /// <summary>No C# file outside a library's two folders names it.</summary>
    [Test]
    public void NoFileOutsideItsFolders_NamesAHardwareLibrary() =>
        Assert.That(FindNamesOutside(CSharpFiles.All), Is.Empty);

    /// <summary>No build file but the drivers' project takes a library.</summary>
    [Test]
    public void OnlyTheDriversProject_TakesAHardwareLibrary() =>
        Assert.That(FindTakersOtherThanTheDrivers(RepositoryFiles.FindRoot()), Is.Empty);

    /// <summary>
    /// The scans read the GPIO adapter, its tests and the drivers' project, so they can't pass by reading nothing.
    /// </summary>
    [Test]
    public void TheScans_ReadTheGpioAdapterItsTestsAndTheDriversProject()
    {
        string root = RepositoryFiles.FindRoot();

        var naming = CSharpFiles.All.Where(file => NamesIn(file).Any(name => name.Library == "System.Device.Gpio"))
            .Select(file => file.Path);
        var takes = ProjectFile.Read(Path.Combine(root, DriversProject)).PackageNames();

        Assert.Multiple(() =>
        {
            Assert.That(naming,
                Is.SupersetOf(new[]
                {
                    $"{DriversFolder}/Presence/Hardware/Gpio/GpioLines.cs",
                    $"{DriversTestsFolder}/Presence/Hardware/Gpio/FakeGpioDriver.cs"
                }));
            Assert.That(takes, Does.Contain("System.Device.Gpio"));
        });
    }

    /// <summary>
    /// A file that names a library outside its folders is named with its line, by a using, a global using's alias or a
    /// name written out in code with global:: or not; one inside its folders, a name in a comment or a string, and a
    /// namespace that only starts the same aren't.
    /// </summary>
    [Test]
    public void AFileNamingALibraryOutsideItsFolders_IsNamed()
    {
        Plant($"{DriversFolder}/Presence/Hardware/Gpio/Lines.cs", "using System.Device.Gpio;\nclass Lines { }");
        Plant($"{DriversTestsFolder}/Presence/Hardware/Gpio/Fake.cs", "using System.Device.Gpio;\nclass Fake { }");
        Plant($"{DriversFolder}/Presence/Hardware/Serial/Port.cs", "using System.IO.Ports;\nclass Port { }");
        Plant($"{DriversFolder}/Presence/Hardware/Gpio/Deep/Pin.cs", "class Pin { System.Device.Gpio.PinMode m; }");
        Plant("src/Nagwag.Devices.Service/Pins.cs", "using System.Device.Gpio;\nclass Pins { }");
        Plant($"{DriversFolder}/Presence/Hardware/Serial/Mode.cs",
            "class Mode\n{\n    System.Device.Gpio.PinMode m;\n}");
        Plant($"{DriversFolder}/Presence/Hardware/Gpio/Port.cs", "global using P = System.IO.Ports.SerialPort;");
        Plant("src/Nagwag.A/Global.cs", "class G\n{\n    global::System.Device.Gpio.PinValue v;\n}");
        Plant("tests/Nagwag.A.Tests/Ports.cs", "class T { void M() => System.IO.Ports.SerialPort.GetPortNames(); }");
        Plant("src/Nagwag.A/Quiet.cs", "// System.Device.Gpio\nclass Q { string s = \"System.IO.Ports\"; }");
        Plant("src/Nagwag.A/Near.cs",
            "using System.IO;\nusing System.Device;\nusing System.IO.PortsLike;\nclass N { }");

        var named = FindNamesOutside(CSharpFiles.In(_base));

        Assert.That(named,
            Is.EqualTo(new[]
            {
                "src/Nagwag.A/Global.cs:3 names System.Device.Gpio",
                $"{DriversFolder}/Presence/Hardware/Gpio/Port.cs:1 names System.IO.Ports",
                $"{DriversFolder}/Presence/Hardware/Serial/Mode.cs:3 names System.Device.Gpio",
                "src/Nagwag.Devices.Service/Pins.cs:1 names System.Device.Gpio",
                "tests/Nagwag.A.Tests/Ports.cs:1 names System.IO.Ports"
            }));
    }

    /// <summary>
    /// A build file other than the drivers' project that takes a library is named, by any case and in a list of
    /// several; the drivers' project, and a package that only starts the same, aren't.
    /// </summary>
    [Test]
    public void ABuildFileOtherThanTheDriversTakingALibrary_IsNamed()
    {
        Plant(DriversProject, Project("System.Device.Gpio", "System.IO.Ports"));
        Plant("src/Nagwag.Devices.Service/Nagwag.Devices.Service.csproj", Project("System.IO.Ports"));
        Plant("tests/Nagwag.A.Tests/Nagwag.A.Tests.csproj", Project("NUnit;system.device.gpio"));
        Plant("src/Nagwag.B/Nagwag.B.csproj", Project("System.Device.Gpio.Extra", "NUnit"));
        Plant("Directory.Build.props", Project("System.IO.Ports"));

        var taking = FindTakersOtherThanTheDrivers(_base);

        Assert.That(taking,
            Is.EqualTo(new[]
            {
                "Directory.Build.props takes System.IO.Ports",
                "src/Nagwag.Devices.Service/Nagwag.Devices.Service.csproj takes System.IO.Ports",
                "tests/Nagwag.A.Tests/Nagwag.A.Tests.csproj takes System.Device.Gpio"
            }));
    }

    /// <summary>Each name of a library a file writes outside the library's two folders, with its line.</summary>
    private static List<string> FindNamesOutside(IEnumerable<CSharpFiles.CSharpFile> files) =>
        files.SelectMany(file => NamesIn(file)
                .Where(name => !Libraries.Single(library => library.Name == name.Library).Allows(file.Path))
                .Select(name => $"{file.Path}:{name.Line} names {name.Library}"))
            .Distinct().Order(StringComparer.Ordinal).ToList();

    /// <summary>
    /// Each library a file names, with its line: every dotted name that starts at System is read whole from the file's
    /// tokens, so a comment or a string, which hold no tokens of their own, never counts.
    /// </summary>
    private static IEnumerable<(string Library, int Line)> NamesIn(CSharpFiles.CSharpFile file)
    {
        var tokens = file.Root.DescendantTokens().ToList();
        for (int at = 0; at < tokens.Count; at++)
        {
            if (!StartsADottedName(tokens, at)) continue;

            string dotted = DottedNameFrom(tokens, at);
            int line = tokens[at].GetLocation().GetLineSpan().StartLinePosition.Line + 1;
            foreach (var library in Libraries.Where(library => library.IsNamedBy(dotted)))
                yield return (library.Name, line);
        }
    }

    /// <summary>A System that no dot stands before, so the name it starts isn't part of a longer one.</summary>
    private static bool StartsADottedName(List<SyntaxToken> tokens, int at) =>
        tokens[at].IsKind(SyntaxKind.IdentifierToken) && tokens[at].ValueText == "System" &&
        (at == 0 || !tokens[at - 1].IsKind(SyntaxKind.DotToken));

    /// <summary>The name from here on, each identifier after a dot joined to it.</summary>
    private static string DottedNameFrom(List<SyntaxToken> tokens, int at)
    {
        var parts = new List<string> { tokens[at].ValueText };
        for (int next = at + 1;
             next + 1 < tokens.Count && tokens[next].IsKind(SyntaxKind.DotToken) &&
             tokens[next + 1].IsKind(SyntaxKind.IdentifierToken);
             next += 2)
            parts.Add(tokens[next + 1].ValueText);

        return string.Join('.', parts);
    }

    /// <summary>Each build file but the drivers' project that takes a library, as its path and the library.</summary>
    private static List<string> FindTakersOtherThanTheDrivers(string root) =>
        BuildFileWalk.Of(root).AllowedBuildFiles
            .Where(path => path != DriversProject)
            .SelectMany(path => PackagesTakenBy(Path.Combine(root, path))
                .SelectMany(package => Libraries.Where(library => library.IsPackage(package)))
                .Select(library => $"{path} takes {library.Name}"))
            .Distinct().Order(StringComparer.Ordinal).ToList();

    /// <summary>Every package a build file takes, each name of a list written with semicolons on its own.</summary>
    private static IEnumerable<string> PackagesTakenBy(string fullPath) =>
        XDocument.Load(fullPath).Root!.Descendants()
            .Where(element => BuildFileAllowList.IsNamed(element.Name.LocalName, PackageReference))
            .SelectMany(element => ((string?)element.Attribute(BuildFileAllowList.Include) ?? "")
                .Split(';', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries));

    /// <summary>Writes a file, and its folder, into the planted tree.</summary>
    private void Plant(string relativePath, string content)
    {
        string path = Path.Combine(_base, relativePath);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, content);
        File.WriteAllText(Path.Combine(_base, RepositoryFiles.SolutionFile), "");
    }

    /// <summary>A project file that takes each of these packages, one item to each.</summary>
    private static string Project(params string[] packages)
    {
        string items = string.Concat(packages.Select(package => $"<{PackageReference} Include=\"{package}\" />"));

        return $"""
                <Project Sdk="Microsoft.NET.Sdk">
                  <ItemGroup>{items}</ItemGroup>
                </Project>
                """;
    }

    /// <summary>
    /// One library that reaches the board, with the folder of the drivers where its adapter lives; the drivers' tests
    /// mirror that folder, and a subfolder of either counts as inside.
    /// </summary>
    private sealed record HardwareLibrary(string Name, string AdapterFolder)
    {
        /// <summary>The library is this dotted name, or the name starts inside it.</summary>
        public bool IsNamedBy(string dotted) =>
            dotted == Name || dotted.StartsWith($"{Name}.", StringComparison.Ordinal);

        /// <summary>The package is this library, whatever its case, as NuGet reads a package's name.</summary>
        public bool IsPackage(string package) => string.Equals(package, Name, StringComparison.OrdinalIgnoreCase);

        /// <summary>A file at this path may name the library, in the adapter's folder or its tests' mirror.</summary>
        public bool Allows(string path) =>
            path.StartsWith($"{DriversFolder}/{AdapterFolder}/", StringComparison.Ordinal) ||
            path.StartsWith($"{DriversTestsFolder}/{AdapterFolder}/", StringComparison.Ordinal);
    }
}

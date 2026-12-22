using System.Xml.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Nagwag.Rules.Tests.Layout;
using Nagwag.Rules.Tests.Projects.Packages;

namespace Nagwag.Rules.Tests.Projects;

/// <summary>
/// Keeps what reaches a board's pins, ports and outside tools in one place each: only the drivers' project takes
/// System.Device.Gpio or System.IO.Ports, only the presence adapter's folder for each, or its unit tests' mirror of it,
/// names the library in code, and only the camera adapter's folder, or its two tests' mirrors, writes the name of the
/// camera's utilities in a string.
/// </summary>
public sealed class HardwareLibrariesTests
{
    /// <summary>The one project that may take the libraries.</summary>
    private const string DriversProject = "src/Nagwag.Devices.Drivers/Nagwag.Devices.Drivers.csproj";

    /// <summary>The drivers' folder, where each library's adapter lives.</summary>
    private const string DriversFolder = "src/Nagwag.Devices.Drivers";

    /// <summary>The drivers' unit tests' folder, which mirrors it.</summary>
    private const string DriversTestsFolder = "tests/Nagwag.Devices.Drivers.Tests";

    /// <summary>The drivers' integration tests' folder, which mirrors it too.</summary>
    private const string DriversIntegrationTestsFolder = "tests/Nagwag.Devices.Drivers.IntegrationTests";

    /// <summary>The item by which a build file takes a package.</summary>
    private const string PackageReference = "PackageReference";

    /// <summary>The start of the camera utilities' names, built in pieces so this file never writes it whole.</summary>
    private const string Rpicam = $"{"rpicam"}-";

    /// <summary>Each library, with the folders it may be named in: its adapter's and the unit tests' mirror.</summary>
    private static readonly HardwareLibrary[] Libraries =
    [
        new("System.Device.Gpio", Mirrored("Presence/Hardware/Gpio")),
        new("System.IO.Ports", Mirrored("Presence/Hardware/Serial"))
    ];

    /// <summary>
    /// Each guarded string, with the folders where it may be written: the camera's utilities only in their adapter's
    /// folder and both its tests' mirrors.
    /// </summary>
    private static readonly GuardedString[] Strings =
    [
        new(Rpicam, [.. Mirrored("Camera/Hardware/Rpicam"), $"{DriversIntegrationTestsFolder}/Camera/Hardware/Rpicam"])
    ];

    /// <summary>The kinds of token that hold a string's text: every literal, and an interpolation's text.</summary>
    private static readonly SyntaxKind[] StringTokens =
    [
        SyntaxKind.StringLiteralToken, SyntaxKind.Utf8StringLiteralToken, SyntaxKind.SingleLineRawStringLiteralToken,
        SyntaxKind.MultiLineRawStringLiteralToken, SyntaxKind.Utf8SingleLineRawStringLiteralToken,
        SyntaxKind.Utf8MultiLineRawStringLiteralToken, SyntaxKind.InterpolatedStringTextToken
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

    /// <summary>No C# file outside a guarded string's folders writes it.</summary>
    [Test]
    public void NoFileOutsideItsFolders_WritesAGuardedString() =>
        Assert.That(FindStringsOutside(CSharpFiles.All), Is.Empty);

    /// <summary>
    /// The scans read the GPIO adapter, its tests, the camera adapter's program and the drivers' project, so they
    /// can't pass by reading nothing.
    /// </summary>
    [Test]
    public void TheScans_ReadTheGpioAdapterItsTestsTheCameraAdapterAndTheDriversProject()
    {
        string root = RepositoryFiles.FindRoot();

        var naming = CSharpFiles.All.Where(file => NamesIn(file).Any(name => name.Library == "System.Device.Gpio"))
            .Select(file => file.Path);
        var writing = CSharpFiles.All.Where(file => StringsIn(file).Any()).Select(file => file.Path);
        var takes = ProjectFile.Read(Path.Combine(root, DriversProject)).PackageNames();

        Assert.Multiple(() =>
        {
            Assert.That(naming,
                Is.SupersetOf(new[]
                {
                    $"{DriversFolder}/Presence/Hardware/Gpio/GpioLines.cs",
                    $"{DriversTestsFolder}/Presence/Hardware/Gpio/FakeGpioDriver.cs"
                }));
            Assert.That(writing, Does.Contain($"{DriversFolder}/Camera/Hardware/Rpicam/RpicamCameraHardware.cs"));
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
    /// A file that writes a guarded string outside its folders is named with its line, in a plain, verbatim, raw,
    /// UTF-8 or interpolated string, at any place in it; one inside the folders or a subfolder of them, the name in a
    /// comment or an identifier, a near name and another path aren't.
    /// </summary>
    [Test]
    public void AFileWritingAGuardedStringOutsideItsFolders_IsNamed()
    {
        Plant("src/Nagwag.Devices.Service/Settings/X.cs", $"class X {{ string p = \"/usr/bin/{Rpicam}still\"; }}");
        Plant($"{DriversFolder}/Camera/Live.cs",
            $"class L\n{{\n    string M(string bin) => $\"{{bin}}/{Rpicam}vid\";\n}}");
        Plant("src/Nagwag.A/Raw.cs", $"class R {{ string s = \"\"\"{Rpicam}hello\"\"\"; }}");
        Plant("src/Nagwag.A/RawHole.cs", $"class H {{ string M(int x) => $\"\"\"{{x}}{Rpicam}jpeg\"\"\"; }}");
        Plant("tests/Nagwag.A.Tests/Bytes.cs",
            $"class B\n{{\n    byte[] u = \"{Rpicam}still\"u8.ToArray();\n    string v = @\"{Rpicam}still\";\n}}");
        Plant($"{DriversFolder}/Camera/Hardware/Rpicam/Still.cs",
            $"class S {{ string p = \"/usr/bin/{Rpicam}still\"; }}");
        Plant($"{DriversFolder}/Camera/Hardware/Rpicam/Deep/Vid.cs", $"class V {{ string p = \"{Rpicam}vid\"; }}");
        Plant($"{DriversTestsFolder}/Camera/Hardware/Rpicam/T.cs", $"class T {{ string p = \"{Rpicam}still\"; }}");
        Plant($"{DriversIntegrationTestsFolder}/Camera/Hardware/Rpicam/I.cs",
            $"class I {{ string p = \"{Rpicam}still\"; }}");
        Plant("src/Nagwag.A/Quiet.cs", $"// {Rpicam}still\nclass RpicamCameraHardware {{ string s = \"rpicamera\"; }}");
        Plant("src/Nagwag.Storage/Block.cs", "class K { string p = \"/sys/dev/block\"; }");

        var written = FindStringsOutside(CSharpFiles.In(_base));

        Assert.That(written,
            Is.EqualTo(new[]
            {
                $"src/Nagwag.A/Raw.cs:1 writes {Rpicam}", $"src/Nagwag.A/RawHole.cs:1 writes {Rpicam}",
                $"{DriversFolder}/Camera/Live.cs:3 writes {Rpicam}",
                $"src/Nagwag.Devices.Service/Settings/X.cs:1 writes {Rpicam}",
                $"tests/Nagwag.A.Tests/Bytes.cs:3 writes {Rpicam}",
                $"tests/Nagwag.A.Tests/Bytes.cs:4 writes {Rpicam}"
            }));
    }

    /// <summary>
    /// Each row keeps its own folders: a library named in the integration tests' mirror is named, though the camera's
    /// utility written in the same project's camera mirror isn't.
    /// </summary>
    [Test]
    public void ALibraryInTheIntegrationTestsMirror_IsNamed_WhereAGuardedStringIsNot()
    {
        Plant($"{DriversIntegrationTestsFolder}/Presence/Hardware/Gpio/X.cs", "using System.Device.Gpio;\nclass X { }");
        Plant($"{DriversIntegrationTestsFolder}/Camera/Hardware/Rpicam/Y.cs",
            $"class Y {{ string p = \"{Rpicam}still\"; }}");

        var files = CSharpFiles.In(_base);

        Assert.Multiple(() =>
        {
            Assert.That(FindNamesOutside(files),
                Is.EqualTo(new[]
                {
                    $"{DriversIntegrationTestsFolder}/Presence/Hardware/Gpio/X.cs:1 names System.Device.Gpio"
                }));
            Assert.That(FindStringsOutside(files), Is.Empty);
        });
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

    /// <summary>Each guarded string a file writes outside the string's folders, with its line.</summary>
    private static List<string> FindStringsOutside(IEnumerable<CSharpFiles.CSharpFile> files) =>
        files.SelectMany(file => StringsIn(file)
                .Where(found => !found.Guarded.Allows(file.Path))
                .Select(found => $"{file.Path}:{found.Line} writes {found.Guarded.Text}"))
            .Distinct().Order(StringComparer.Ordinal).ToList();

    /// <summary>
    /// Each guarded string a file writes, with its line: read from the text of every string token, so a comment or an
    /// identifier never counts, and a string built from pieces can't be seen.
    /// </summary>
    private static IEnumerable<(GuardedString Guarded, int Line)> StringsIn(CSharpFiles.CSharpFile file) =>
        file.Root.DescendantTokens()
            .Where(token => StringTokens.Contains(token.Kind()))
            .SelectMany(token => Strings
                .Where(guarded => token.Text.Contains(guarded.Text, StringComparison.Ordinal))
                .Select(guarded => (guarded, token.GetLocation().GetLineSpan().StartLinePosition.Line + 1)));

    /// <summary>An adapter's folder in the drivers and its mirror in the drivers' unit tests.</summary>
    private static string[] Mirrored(string adapterFolder) =>
        [$"{DriversFolder}/{adapterFolder}", $"{DriversTestsFolder}/{adapterFolder}"];

    /// <summary>Whether the path is inside one of these folders, a subfolder counting as inside.</summary>
    private static bool IsInsideAny(string path, string[] folders) =>
        folders.Any(folder => path.StartsWith($"{folder}/", StringComparison.Ordinal));

    /// <summary>One library that reaches the board, with the folders where it may be named.</summary>
    private sealed record HardwareLibrary(string Name, string[] Folders)
    {
        /// <summary>The library is this dotted name, or the name starts inside it.</summary>
        public bool IsNamedBy(string dotted) =>
            dotted == Name || dotted.StartsWith($"{Name}.", StringComparison.Ordinal);

        /// <summary>The package is this library, whatever its case, as NuGet reads a package's name.</summary>
        public bool IsPackage(string package) => string.Equals(package, Name, StringComparison.OrdinalIgnoreCase);

        /// <summary>A file at this path may name the library.</summary>
        public bool Allows(string path) => IsInsideAny(path, Folders);
    }

    /// <summary>One string that reaches an outside tool, found anywhere in a string, and where it may be.</summary>
    private sealed record GuardedString(string Text, string[] Folders)
    {
        /// <summary>A file at this path may write the string.</summary>
        public bool Allows(string path) => IsInsideAny(path, Folders);
    }
}

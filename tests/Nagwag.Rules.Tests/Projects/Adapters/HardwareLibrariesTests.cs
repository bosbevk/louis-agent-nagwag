using System.Xml.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Nagwag.Rules.Tests.Layout;
using Nagwag.Rules.Tests.Projects.Packages;
using static Nagwag.Rules.Tests.Projects.Adapters.AdapterFolders;

namespace Nagwag.Rules.Tests.Projects.Adapters;

/// <summary>
/// Keeps what reaches a board's pins, buses, pulses and ports in one place each: only the drivers' project takes the
/// packages, and only an adapter's own folder, or its tests' mirror of it, names its library in code.
/// </summary>
public sealed class HardwareLibrariesTests
{
    /// <summary>The one project that may take the libraries.</summary>
    private const string DriversProject = "src/Nagwag.Devices.Drivers/Nagwag.Devices.Drivers.csproj";

    /// <summary>The item by which a build file takes a package.</summary>
    private const string PackageReference = "PackageReference";

    /// <summary>The packages the libraries come in; the GPIO one holds every library under System.Device.</summary>
    private static readonly string[] Packages = ["System.Device.Gpio", "System.IO.Ports"];

    /// <summary>
    /// Each library, with the folders it may be named in: its adapter's and the unit tests' mirror. One with no folder
    /// is refused everywhere, and the last row is what sits straight in System.Device, under none of the others.
    /// </summary>
    private static readonly HardwareLibrary[] Libraries =
    [
        new("System.Device.Gpio", Mirrored("Presence/Hardware/Gpio")),
        new("System.IO.Ports", Mirrored("Presence/Hardware/Serial")),
        new("System.Device.I2c", Mirrored("Adc/I2c")),
        new("System.Device.Pwm", Mirrored("Motors/Hardware/Pwm")),
        new("System.Device.Spi", []),
        new("System.Device", [])
    ];

    /// <summary>Every namespace that sits above a library, such as System, worked out from the libraries.</summary>
    private static readonly HashSet<string> NamespacesAbove = Libraries
        .SelectMany(library => library.Name.Select((letter, at) => (letter, at))
            .Where(found => found.letter == '.')
            .Select(found => library.Name[..found.at]))
        .ToHashSet();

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
    /// The scans read the GPIO adapter, the angle chip's, the pulse's, a fake of each and the drivers' project, so they
    /// can't pass by reading nothing.
    /// </summary>
    [Test]
    public void TheScans_ReadTheAdaptersTheirFakesAndTheDriversProject()
    {
        string root = RepositoryFiles.FindRoot();

        var naming = CSharpFiles.All
            .SelectMany(file => FindLibraryNames(file).Select(name => $"{file.Path} names {name.Library}")).Distinct();
        var takes = ProjectFile.Read(Path.Combine(root, DriversProject)).PackageNames();

        Assert.Multiple(() =>
        {
            Assert.That(naming,
                Is.SupersetOf(new[]
                {
                    $"{DriversFolder}/Presence/Hardware/Gpio/GpioLines.cs names System.Device.Gpio",
                    $"{DriversTestsFolder}/Presence/Hardware/Gpio/FakeGpioDriver.cs names System.Device.Gpio",
                    $"{DriversFolder}/Adc/I2c/Ads1115.cs names System.Device.I2c",
                    $"{DriversTestsFolder}/Adc/I2c/FakeI2cDevice.cs names System.Device.I2c",
                    $"{DriversFolder}/Motors/Hardware/Pwm/PwmPulseOutput.cs names System.Device.Pwm",
                    $"{DriversTestsFolder}/Motors/Hardware/Pwm/FakePwmChannel.cs names System.Device.Pwm"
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
            "using System.IO;\nusing System.DeviceLike;\nusing System.IO.PortsLike;\nclass N { }");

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
    /// A library named in the integration tests' mirror is named: no library may go there, though the camera's utility
    /// may.
    /// </summary>
    [Test]
    public void ALibraryInTheIntegrationTestsMirror_IsNamed()
    {
        Plant($"{DriversIntegrationTestsFolder}/Presence/Hardware/Gpio/X.cs", "using System.Device.Gpio;\nclass X { }");

        var files = CSharpFiles.In(_base);

        Assert.That(FindNamesOutside(files),
            Is.EqualTo(new[]
            {
                $"{DriversIntegrationTestsFolder}/Presence/Hardware/Gpio/X.cs:1 names System.Device.Gpio"
            }));
    }

    /// <summary>
    /// The angle chip's bus and the pulses each keep to their own adapter's folder and its tests' mirror: one named in
    /// the other's folder, in the folder above its own, in one that only starts the same or in the service is named.
    /// </summary>
    [Test]
    public void ABusOrPulseLibraryOutsideItsFolder_IsNamed()
    {
        Plant($"{DriversFolder}/Adc/I2c/Chip.cs", "using System.Device.I2c;\nclass Chip { }");
        Plant($"{DriversFolder}/Adc/I2c/Deep/Bus.cs", "class Bus { System.Device.I2c.I2cBus b; }");
        Plant($"{DriversTestsFolder}/Adc/I2c/FakeChip.cs", "using System.Device.I2c;\nclass FakeChip { }");
        Plant($"{DriversFolder}/Motors/Hardware/Pwm/Pulse.cs", "using System.Device.Pwm;\nclass Pulse { }");
        Plant($"{DriversTestsFolder}/Motors/Hardware/Pwm/FakePulse.cs", "using System.Device.Pwm;\nclass F { }");
        Plant($"{DriversFolder}/Motors/Quiet.cs",
            "// System.Device.Pwm\nclass Q { string s = \"System.Device.I2c\"; }");
        Plant($"{DriversFolder}/Adc/Above.cs", "using System.Device.I2c;\nclass Above { }");
        Plant($"{DriversFolder}/Adc/I2c/Wrong.cs", "class Wrong\n{\n    System.Device.Pwm.PwmChannel c;\n}");
        Plant($"{DriversFolder}/Motors/Hardware/Pwm/Wrong.cs", "using System.Device.I2c;\nclass Wrong { }");
        Plant($"{DriversFolder}/Motors/Hardware/PwmLike/Near.cs", "using System.Device.Pwm;\nclass Near { }");
        Plant("src/Nagwag.Devices.Service/Turn.cs", "using static System.Device.Pwm.PwmChannel;\nclass Turn { }");

        var named = FindNamesOutside(CSharpFiles.In(_base));

        Assert.That(named,
            Is.EqualTo(new[]
            {
                $"{DriversFolder}/Adc/Above.cs:1 names System.Device.I2c",
                $"{DriversFolder}/Adc/I2c/Wrong.cs:3 names System.Device.Pwm",
                $"{DriversFolder}/Motors/Hardware/Pwm/Wrong.cs:1 names System.Device.I2c",
                $"{DriversFolder}/Motors/Hardware/PwmLike/Near.cs:1 names System.Device.Pwm",
                "src/Nagwag.Devices.Service/Turn.cs:1 names System.Device.Pwm"
            }));
    }

    /// <summary>
    /// The SPI library and the types that sit straight in System.Device have no folder, so each is named wherever it
    /// is, inside another adapter's folder too, and so is a using or an alias of System.Device itself.
    /// </summary>
    [Test]
    public void SpiAndTheBareDeviceTypes_AreNamedEverywhere()
    {
        Plant($"{DriversFolder}/Adc/I2c/Spi.cs", "class S { global::System.Device.Spi.SpiDevice d; }");
        Plant($"{DriversTestsFolder}/Motors/Hardware/Pwm/Info.cs", "class I { System.Device.ComponentInformation c; }");
        Plant($"{DriversFolder}/Presence/Hardware/Gpio/Alias.cs", "using D = System.Device;\nclass A { D.Pwm.X x; }");
        Plant("src/Nagwag.A/Bare.cs", "using System.Device;\nclass B { ComponentInformation c; }");
        Plant("src/Nagwag.A/Near.cs", "using System.DeviceLike;\nclass N { Mine.System.Device.Spi.X x; }");
        Plant($"{DriversFolder}/Presence/Hardware/Gpio/Lines.cs", "using System.Device.Gpio;\nclass Lines { }");

        var named = FindNamesOutside(CSharpFiles.In(_base));

        Assert.That(named,
            Is.EqualTo(new[]
            {
                "src/Nagwag.A/Bare.cs:1 names System.Device",
                $"{DriversFolder}/Adc/I2c/Spi.cs:1 names System.Device.Spi",
                $"{DriversFolder}/Presence/Hardware/Gpio/Alias.cs:1 names System.Device",
                $"{DriversTestsFolder}/Motors/Hardware/Pwm/Info.cs:1 names System.Device"
            }));
    }

    /// <summary>
    /// A using that lets other code write a library's name short is named in any folder: an alias of a namespace above
    /// a library, and a global using of a library, even in its adapter's folder. A plain using of either, and an alias
    /// of anything else, aren't.
    /// </summary>
    [Test]
    public void AUsingThatShortensALibrarysName_IsNamed()
    {
        Plant("src/Nagwag.A/Root.cs", "using S = System;\nclass R { S.Device.Pwm.PwmChannel c; }");
        Plant("src/Nagwag.A/Parent.cs", "using I = global::System.IO;\nclass P { I.Ports.SerialPort p; }");
        Plant($"{DriversFolder}/Motors/Hardware/Pwm/Short.cs", "global using S = System;");
        Plant($"{DriversFolder}/Presence/Hardware/Serial/Wide.cs", "global using System.IO.Ports;");
        Plant("src/Nagwag.A/Plain.cs",
            """
            using System;
            using System.IO;
            using T = System.Text;
            using P = System.IO.Path;
            using D = System.ComponentModel.DescriptionAttribute;
            """);
        Plant($"{DriversFolder}/Motors/Hardware/Pwm/Own.cs",
            "using System.Device.Pwm;\nusing C = System.Device.Pwm.PwmChannel;");

        var named = FindNamesOutside(CSharpFiles.In(_base));

        Assert.That(named,
            Is.EqualTo(new[]
            {
                "src/Nagwag.A/Parent.cs:1 names System.IO", "src/Nagwag.A/Root.cs:1 names System",
                $"{DriversFolder}/Motors/Hardware/Pwm/Short.cs:1 names System",
                $"{DriversFolder}/Presence/Hardware/Serial/Wide.cs:1 names System.IO.Ports"
            }));
    }

    /// <summary>
    /// Every library that may be named somewhere is named by an adapter there, so no row reads nothing, and a misnamed
    /// folder shows here.
    /// </summary>
    [Test]
    public void EveryRowWithAFolder_HasItsAdapterThere() =>
        Assert.That(FindRowsWithNoAdapter(CSharpFiles.All), Is.Empty);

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

    /// <summary>
    /// Each name of a library a file writes outside the library's two folders, and each using anywhere that would let
    /// other code write one short, with its line.
    /// </summary>
    private static List<string> FindNamesOutside(IEnumerable<CSharpFiles.CSharpFile> files) =>
        files.SelectMany(file => FindLibraryNames(file)
                .Where(name => !Libraries.Single(library => library.Name == name.Library).Allows(file.Path))
                .Concat(FindShortcuts(file))
                .Select(name => $"{file.Path}:{name.Line} names {name.Library}"))
            .Distinct().Order(StringComparer.Ordinal).ToList();

    /// <summary>Each library a file names, with its line.</summary>
    private static IEnumerable<(string Library, int Line)> FindLibraryNames(CSharpFiles.CSharpFile file) =>
        from name in ReadDottedNames(file.Root)
        let library = FindLibrary(name.Dotted)
        where library is not null
        select (library, name.Line);

    /// <summary>
    /// Each using in a file that shortens a library's name for the code after it or in other files, as the name it
    /// opens, with its line.
    /// </summary>
    private static IEnumerable<(string Library, int Line)> FindShortcuts(CSharpFiles.CSharpFile file) =>
        from directive in file.Root.DescendantNodes().OfType<UsingDirectiveSyntax>()
        from name in ReadDottedNames(directive.NamespaceOrType)
        let opened = FindOpened(directive, name.Dotted)
        where opened is not null
        select (opened, name.Line);

    /// <summary>What a using of this name opens past the folders' rule, if anything.</summary>
    private static string? FindOpened(UsingDirectiveSyntax directive, string dotted) => directive switch
    {
        // Through an alias of a namespace above a library, the library is written without its own name.
        { Alias: not null } when NamespacesAbove.Contains(dotted) => dotted,
        // A global using reaches every file of the project, so its own file's folder says nothing.
        _ when directive.GlobalKeyword.IsKind(SyntaxKind.GlobalKeyword) => FindLibrary(dotted),
        _ => null
    };

    /// <summary>The longest library this dotted name is in, if any.</summary>
    private static string? FindLibrary(string dotted) =>
        Libraries.Where(library => library.IsNamedBy(dotted)).MaxBy(library => library.Name.Length)?.Name;

    /// <summary>
    /// Every dotted name below this node that starts at System, with its line: read whole from the tokens, so a
    /// comment or a string, which hold no tokens of their own, never counts.
    /// </summary>
    private static IEnumerable<(string Dotted, int Line)> ReadDottedNames(SyntaxNode node)
    {
        var tokens = node.DescendantTokens().ToList();
        for (int at = 0; at < tokens.Count; at++)
        {
            if (!StartsADottedName(tokens, at)) continue;

            yield return (ReadDottedName(tokens, at), CSharpFiles.CSharpFile.FindLine(tokens[at].GetLocation()));
        }
    }

    /// <summary>A System that no dot stands before, so the name it starts isn't part of a longer one.</summary>
    private static bool StartsADottedName(List<SyntaxToken> tokens, int at) =>
        tokens[at].IsKind(SyntaxKind.IdentifierToken) && tokens[at].ValueText == "System" &&
        (at == 0 || !tokens[at - 1].IsKind(SyntaxKind.DotToken));

    /// <summary>The name from here on, each identifier after a dot joined to it.</summary>
    internal static string ReadDottedName(List<SyntaxToken> tokens, int at)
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
            .SelectMany(path => ReadTakenPackages(Path.Combine(root, path))
                .SelectMany(taken => Packages.Where(package => IsSamePackage(package, taken)))
                .Select(package => $"{path} takes {package}"))
            .Distinct().Order(StringComparer.Ordinal).ToList();

    /// <summary>Two names of one package, whatever their case, as NuGet reads a package's name.</summary>
    private static bool IsSamePackage(string package, string taken) =>
        string.Equals(package, taken, StringComparison.OrdinalIgnoreCase);

    /// <summary>Every package a build file takes, each name of a list written with semicolons on its own.</summary>
    private static IEnumerable<string> ReadTakenPackages(string fullPath) =>
        XDocument.Load(fullPath).Root!.Descendants()
            .Where(element => BuildFileAllowList.IsNamed(element.Name.LocalName, PackageReference))
            .SelectMany(element => ((string?)element.Attribute(BuildFileAllowList.Include) ?? "")
                .Split(';', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries));

    /// <summary>Writes a file, and its folder, into this test's own planted tree.</summary>
    private void Plant(string relativePath, string content) => Plant(_base, relativePath, content);

    /// <summary>Writes a file, and its folder, into the planted tree at this root.</summary>
    internal static void Plant(string root, string relativePath, string content)
    {
        string path = Path.Combine(root, relativePath);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, content);
        File.WriteAllText(Path.Combine(root, RepositoryFiles.SolutionFile), "");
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
    /// Each row with a folder whose adapter these files don't hold: no file in the adapter's own folder, its first,
    /// names the row's library.
    /// </summary>
    private static List<string> FindRowsWithNoAdapter(IReadOnlyList<CSharpFiles.CSharpFile> files) =>
        Libraries.Where(library => library.Folders.Length > 0)
            .Where(library => !files.Any(file => IsInsideAny(file.Path, library.Folders[..1]) &&
                                                 FindLibraryNames(file).Any(name => name.Library == library.Name)))
            .Select(library => library.Name)
            .ToList();

    /// <summary>One library that reaches the board, with the folders where it may be named.</summary>
    private sealed record HardwareLibrary(string Name, string[] Folders)
    {
        /// <summary>The library is this dotted name, or the name starts inside it.</summary>
        public bool IsNamedBy(string dotted) =>
            dotted == Name || dotted.StartsWith($"{Name}.", StringComparison.Ordinal);

        /// <summary>A file at this path may name the library.</summary>
        public bool Allows(string path) => IsInsideAny(path, Folders);
    }
}

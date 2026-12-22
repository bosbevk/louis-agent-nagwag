using System.Xml.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Nagwag.Rules.Tests.Layout;
using Nagwag.Rules.Tests.Projects.Packages;

namespace Nagwag.Rules.Tests.Projects;

/// <summary>
/// Keeps what reaches a board's pins, buses, pulses, ports and outside tools in one place each: only the drivers'
/// project takes the packages, and only an adapter's own folder, or its tests' mirrors of it, names its library in code
/// or writes its guarded string, the camera utilities' name or one of the kernel's paths.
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

    /// <summary>The kernel's folder for a board's pulses, built in pieces as the camera's name is.</summary>
    private const string PulsePath = $"{"/sys/class"}/pwm";

    /// <summary>The kernel's folder for the temperature probes' wire, built in pieces too.</summary>
    private const string ProbePath = $"{"/sys/bus"}/w1";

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

    /// <summary>
    /// Each guarded string, with the folders where it may be written: the camera's utilities only in their adapter's
    /// folder and both its tests' mirrors, and each of the kernel's paths in its adapter's folder and its mirror.
    /// </summary>
    private static readonly GuardedString[] Strings =
    [
        new(Rpicam, [.. Mirrored("Camera/Hardware/Rpicam"), $"{DriversIntegrationTestsFolder}/Camera/Hardware/Rpicam"]),
        new(PulsePath, Mirrored("Motors/Hardware/Pwm")),
        new(ProbePath, Mirrored("Motors/Hardware/OneWire"))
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
    /// Each of the kernel's paths keeps to its own adapter's folder and its tests' mirror, plain or interpolated: one
    /// written in the other's folder is named, and a path in a comment or another of the kernel's isn't.
    /// </summary>
    [Test]
    public void AKernelPathOutsideItsFolder_IsNamed()
    {
        string enable = $"class E {{ string p = \"{PulsePath}/pwmchip0/pwm0/enable\"; }}";
        string slave = $"class W\n{{\n    string M(string rom) => $\"{ProbePath}/devices/{{rom}}/w1_slave\";\n}}";
        Plant($"{DriversFolder}/Motors/Hardware/Pwm/Enable.cs", enable);
        Plant($"{DriversTestsFolder}/Motors/Hardware/Pwm/EnableTests.cs", enable);
        Plant($"{DriversFolder}/Motors/Hardware/OneWire/Probe.cs", slave);
        Plant($"{DriversTestsFolder}/Motors/Hardware/OneWire/ProbeTests.cs", slave);
        Plant($"{DriversFolder}/Motors/Quiet.cs", $"// {PulsePath} and {ProbePath}\nclass Q {{ }}");
        Plant("src/Nagwag.Storage/Block.cs", "class K { string p = \"/sys/dev/block\"; }");
        Plant("src/Nagwag.Devices.Service/Enable.cs", enable);
        Plant($"{DriversFolder}/Motors/Probe.cs", slave);
        Plant($"{DriversFolder}/Motors/Hardware/OneWire/Wrong.cs", enable);
        Plant($"{DriversFolder}/Motors/Hardware/Pwm/Wrong.cs", slave);

        var written = FindStringsOutside(CSharpFiles.In(_base));

        Assert.That(written,
            Is.EqualTo(new[]
            {
                $"{DriversFolder}/Motors/Hardware/OneWire/Wrong.cs:1 writes {PulsePath}",
                $"{DriversFolder}/Motors/Hardware/Pwm/Wrong.cs:3 writes {ProbePath}",
                $"{DriversFolder}/Motors/Probe.cs:3 writes {ProbePath}",
                $"src/Nagwag.Devices.Service/Enable.cs:1 writes {PulsePath}"
            }));
    }

    /// <summary>
    /// The rows whose folder holds no adapter today are these and no others, so a row that reads nothing is known, and
    /// an adapter's arrival or a misnamed folder shows here.
    /// </summary>
    [Test]
    public void TheRowsWithNoAdapterYet_AreTheseAndNoOthers() =>
        Assert.That(FindRowsWithNoAdapter(CSharpFiles.All),
            Is.EquivalentTo(new[] { "System.Device.I2c", "System.Device.Pwm", PulsePath, ProbePath }));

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
        files.SelectMany(file => NamesIn(file)
                .Where(name => !Libraries.Single(library => library.Name == name.Library).Allows(file.Path))
                .Concat(ShortcutsIn(file))
                .Select(name => $"{file.Path}:{name.Line} names {name.Library}"))
            .Distinct().Order(StringComparer.Ordinal).ToList();

    /// <summary>Each library a file names, with its line.</summary>
    private static IEnumerable<(string Library, int Line)> NamesIn(CSharpFiles.CSharpFile file) =>
        from name in DottedNamesIn(file.Root)
        let library = LibraryOf(name.Dotted)
        where library is not null
        select (library, name.Line);

    /// <summary>
    /// Each using in a file that shortens a library's name for the code after it or in other files, as the name it
    /// opens, with its line.
    /// </summary>
    private static IEnumerable<(string Library, int Line)> ShortcutsIn(CSharpFiles.CSharpFile file) =>
        from directive in file.Root.DescendantNodes().OfType<UsingDirectiveSyntax>()
        from name in DottedNamesIn(directive.NamespaceOrType)
        let opened = OpenedBy(directive, name.Dotted)
        where opened is not null
        select (opened, name.Line);

    /// <summary>What a using of this name opens past the folders' rule, if anything.</summary>
    private static string? OpenedBy(UsingDirectiveSyntax directive, string dotted) => directive switch
    {
        // Through an alias of a namespace above a library, the library is written without its own name.
        { Alias: not null } when NamespacesAbove.Contains(dotted) => dotted,
        // A global using reaches every file of the project, so its own file's folder says nothing.
        _ when directive.GlobalKeyword.IsKind(SyntaxKind.GlobalKeyword) => LibraryOf(dotted),
        _ => null
    };

    /// <summary>The longest library this dotted name is in, if any.</summary>
    private static string? LibraryOf(string dotted) =>
        Libraries.Where(library => library.IsNamedBy(dotted)).MaxBy(library => library.Name.Length)?.Name;

    /// <summary>
    /// Every dotted name below this node that starts at System, with its line: read whole from the tokens, so a
    /// comment or a string, which hold no tokens of their own, never counts.
    /// </summary>
    private static IEnumerable<(string Dotted, int Line)> DottedNamesIn(SyntaxNode node)
    {
        var tokens = node.DescendantTokens().ToList();
        for (int at = 0; at < tokens.Count; at++)
        {
            if (!StartsADottedName(tokens, at)) continue;

            yield return (DottedNameFrom(tokens, at),
                tokens[at].GetLocation().GetLineSpan().StartLinePosition.Line + 1);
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
                .SelectMany(taken => Packages.Where(package => IsSamePackage(package, taken)))
                .Select(package => $"{path} takes {package}"))
            .Distinct().Order(StringComparer.Ordinal).ToList();

    /// <summary>Two names of one package, whatever their case, as NuGet reads a package's name.</summary>
    private static bool IsSamePackage(string package, string taken) =>
        string.Equals(package, taken, StringComparison.OrdinalIgnoreCase);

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

    /// <summary>
    /// Each row with a folder whose adapter these files don't hold: no file in the adapter's own folder, its first,
    /// names the row's library or writes its string.
    /// </summary>
    private static List<string> FindRowsWithNoAdapter(IReadOnlyList<CSharpFiles.CSharpFile> files)
    {
        var libraries = Libraries.Where(library => library.Folders.Length > 0)
            .Where(library => !files.Any(file => IsInsideAny(file.Path, library.Folders[..1]) &&
                                                 NamesIn(file).Any(name => name.Library == library.Name)))
            .Select(library => library.Name);
        var strings = Strings
            .Where(guarded => !files.Any(file => IsInsideAny(file.Path, guarded.Folders[..1]) &&
                                                 StringsIn(file).Any(found => found.Guarded == guarded)))
            .Select(guarded => guarded.Text);

        return [.. libraries, .. strings];
    }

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

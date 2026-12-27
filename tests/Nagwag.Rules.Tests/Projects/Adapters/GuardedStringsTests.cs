using Microsoft.CodeAnalysis.CSharp;
using Nagwag.Rules.Tests.Layout;
using static Nagwag.Rules.Tests.Projects.Adapters.AdapterFolders;

namespace Nagwag.Rules.Tests.Projects.Adapters;

/// <summary>
/// Keeps each string that reaches an outside tool or the kernel in one place: only an adapter's own folder, or its
/// tests' mirrors of it, writes the camera utilities' name or one of the kernel's paths.
/// </summary>
public sealed class GuardedStringsTests
{
    /// <summary>The start of the camera utilities' names, built in pieces so this file never writes it whole.</summary>
    private const string Rpicam = $"{"rpicam"}-";

    /// <summary>The kernel's folder for a board's pulses, built in pieces as the camera's name is.</summary>
    private const string PulsePath = $"{"/sys/class"}/pwm";

    /// <summary>The kernel's folder for the temperature probes' wire, built in pieces too.</summary>
    private const string ProbePath = $"{"/sys/bus"}/w1";

    /// <summary>The kernel's list of the board's own hardware, built in pieces too.</summary>
    private const string TreePath = $"{"/proc"}/device-tree";

    /// <summary>The kernel's folder for what it measures the warmth of, built in pieces too.</summary>
    private const string HeatPath = $"{"/sys/class"}/thermal";

    /// <summary>The kernel's folder for the wires the camera's chip is on, built in pieces too.</summary>
    private const string ChipPath = $"{"/sys/bus"}/i2c";

    /// <summary>
    /// Each guarded string, with the folders where it may be written: the camera's utilities only in their adapter's
    /// folder and both its tests' mirrors, and each of the kernel's paths in its adapter's folder and its mirror.
    /// </summary>
    private static readonly GuardedString[] Strings =
    [
        new(Rpicam, [.. Mirrored("Camera/Hardware/Rpicam"), $"{DriversIntegrationTestsFolder}/Camera/Hardware/Rpicam"]),
        new(PulsePath, Mirrored("Motors/Hardware/Pwm")),
        new(ProbePath, Mirrored("Motors/Hardware/OneWire")),
        new(TreePath, Mirrored("Board/Hardware/Proc")),
        new(HeatPath, Mirrored("Board/Heat/Hardware/Sysfs")),
        new(ChipPath, Mirrored("Camera/Heat/Hardware/Power"))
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

    /// <summary>No C# file outside a guarded string's folders writes it.</summary>
    [Test]
    public void NoFileOutsideItsFolders_WritesAGuardedString() =>
        Assert.That(FindStringsOutside(CSharpFiles.All), Is.Empty);

    /// <summary>
    /// The scan reads the camera adapter's program, the pulse adapter's folder, the probe adapter's with its tests',
    /// the board's own list, its thermometer's folder and the camera's, so it can't pass by reading nothing.
    /// </summary>
    [Test]
    public void TheScan_ReadsTheAdapters()
    {
        var writing = CSharpFiles.All
            .SelectMany(file => StringsIn(file).Select(found => $"{file.Path} writes {found.Guarded.Text}"));

        Assert.That(writing,
            Is.SupersetOf(new[]
            {
                $"{DriversFolder}/Camera/Hardware/Rpicam/RpicamCameraHardware.cs writes {Rpicam}",
                $"{DriversFolder}/Motors/Hardware/Pwm/SysfsPwmEnable.cs writes {PulsePath}",
                $"{DriversFolder}/Motors/Hardware/OneWire/OneWireTemperatureProbe.cs writes {ProbePath}",
                $"{DriversTestsFolder}/Motors/Hardware/OneWire/OneWireTemperatureProbeTests.cs writes {ProbePath}",
                $"{DriversFolder}/Board/Hardware/Proc/ProcDeviceTree.cs writes {TreePath}",
                $"{DriversFolder}/Board/Heat/Hardware/Sysfs/SysfsPiThermometer.cs writes {HeatPath}",
                $"{DriversFolder}/Camera/Heat/Hardware/Power/SysfsCameraPower.cs writes {ChipPath}"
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
    /// Each of the kernel's paths keeps to its own adapter's folder and its tests' mirror, plain or interpolated: one
    /// written in the other's folder is named, and a path in a comment or another of the kernel's isn't.
    /// </summary>
    [Test]
    public void AKernelPathOutsideItsFolder_IsNamed()
    {
        string enable = $"class E {{ string p = \"{PulsePath}/pwmchip0/pwm0/enable\"; }}";
        string slave = $"class W\n{{\n    string M(string rom) => $\"{ProbePath}/devices/{{rom}}/w1_slave\";\n}}";
        string tree = $"class D {{ string p = \"{TreePath}\"; }}";
        string heat = $"class H {{ string p = \"{HeatPath}\"; }}";
        string chip = $"class C {{ string p = \"{ChipPath}/drivers\"; }}";
        Plant($"{DriversFolder}/Motors/Hardware/Pwm/Enable.cs", enable);
        Plant($"{DriversTestsFolder}/Motors/Hardware/Pwm/EnableTests.cs", enable);
        Plant($"{DriversFolder}/Motors/Hardware/OneWire/Probe.cs", slave);
        Plant($"{DriversTestsFolder}/Motors/Hardware/OneWire/ProbeTests.cs", slave);
        Plant($"{DriversFolder}/Board/Hardware/Proc/Tree.cs", tree);
        Plant($"{DriversTestsFolder}/Board/Hardware/Proc/TreeTests.cs", tree);
        Plant($"{DriversFolder}/Board/Heat/Hardware/Sysfs/Heat.cs", heat);
        Plant($"{DriversTestsFolder}/Board/Heat/Hardware/Sysfs/HeatTests.cs", heat);
        Plant($"{DriversFolder}/Camera/Heat/Hardware/Power/Chip.cs", chip);
        Plant($"{DriversTestsFolder}/Camera/Heat/Hardware/Power/ChipTests.cs", chip);
        Plant($"{DriversFolder}/Motors/Quiet.cs",
            $"// {PulsePath}, {ProbePath}, {TreePath}, {HeatPath} and {ChipPath}\nclass Q {{ }}");
        Plant("src/Nagwag.Storage/Block.cs", "class K { string p = \"/sys/dev/block\"; }");
        Plant("src/Nagwag.Storage/Major.cs", "class M { string p = \"/proc/devices\"; }");
        Plant("src/Nagwag.Devices.Service/Enable.cs", enable);
        Plant($"{DriversFolder}/Motors/Probe.cs", slave);
        Plant($"{DriversFolder}/Motors/Hardware/OneWire/Wrong.cs", enable);
        Plant($"{DriversFolder}/Motors/Hardware/Pwm/Wrong.cs", slave);
        Plant($"{DriversFolder}/Board/Wrong.cs", tree);
        Plant($"{DriversFolder}/Board/Heat/Wrong.cs", heat);
        Plant($"{DriversFolder}/Camera/Heat/Wrong.cs", chip);
        Plant("tests/Nagwag.Devices.Service.Tests/Bench/Wrong.cs", tree);

        var written = FindStringsOutside(CSharpFiles.In(_base));

        Assert.That(written,
            Is.EqualTo(new[]
            {
                $"{DriversFolder}/Board/Heat/Wrong.cs:1 writes {HeatPath}",
                $"{DriversFolder}/Board/Wrong.cs:1 writes {TreePath}",
                $"{DriversFolder}/Camera/Heat/Wrong.cs:1 writes {ChipPath}",
                $"{DriversFolder}/Motors/Hardware/OneWire/Wrong.cs:1 writes {PulsePath}",
                $"{DriversFolder}/Motors/Hardware/Pwm/Wrong.cs:3 writes {ProbePath}",
                $"{DriversFolder}/Motors/Probe.cs:3 writes {ProbePath}",
                $"src/Nagwag.Devices.Service/Enable.cs:1 writes {PulsePath}",
                $"tests/Nagwag.Devices.Service.Tests/Bench/Wrong.cs:1 writes {TreePath}"
            }));
    }

    /// <summary>
    /// Every row's folder holds its adapter, so no row reads nothing, and a misnamed folder or an adapter that has gone
    /// shows here.
    /// </summary>
    [Test]
    public void EveryRow_HasItsAdapter() =>
        Assert.That(FindRowsWithNoAdapter(CSharpFiles.All), Is.Empty);

    /// <summary>Writes a file, and its folder, into this test's own planted tree.</summary>
    private void Plant(string relativePath, string content) =>
        HardwareLibrariesTests.Plant(_base, relativePath, content);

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
    /// Each row whose adapter these files don't hold: no file in the adapter's own folder, its first, writes the row's
    /// string.
    /// </summary>
    private static List<string> FindRowsWithNoAdapter(IReadOnlyList<CSharpFiles.CSharpFile> files) =>
        Strings
            .Where(guarded => !files.Any(file => IsInsideAny(file.Path, guarded.Folders[..1]) &&
                                                 StringsIn(file).Any(found => found.Guarded == guarded)))
            .Select(guarded => guarded.Text)
            .ToList();

    /// <summary>One string that reaches an outside tool, found anywhere in a string, and where it may be.</summary>
    private sealed record GuardedString(string Text, string[] Folders)
    {
        /// <summary>A file at this path may write the string.</summary>
        public bool Allows(string path) => IsInsideAny(path, Folders);
    }
}

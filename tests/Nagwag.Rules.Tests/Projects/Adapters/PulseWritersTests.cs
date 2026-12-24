using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Nagwag.Rules.Tests.Layout;
using static Nagwag.Rules.Tests.Projects.Adapters.AdapterFolders;

namespace Nagwag.Rules.Tests.Projects.Adapters;

/// <summary>
/// Keeps the head's motors in one pair of hands: only its loop sends or stops a pulse, or makes an edge of the
/// heartbeat. A second hand could start a pulse the loop believes is off, or keep the motors' supply on for a loop that
/// is stuck. The pin beneath an edge has one taker too.
/// </summary>
public sealed class PulseWritersTests
{
    /// <summary>The port whose every member changes a motor's pulse.</summary>
    private const string PulsePort = $"{DriversFolder}/Motors/Hardware/IPulseOutput.cs";

    /// <summary>The port whose one member keeps the switch in the motors' supply closed.</summary>
    private const string HeartbeatPort = $"{DriversFolder}/Motors/Hardware/Supply/IHeartbeatLine.cs";

    /// <summary>The one folder whose files may call them.</summary>
    private const string LoopFolder = $"{DriversFolder}/Motors/Loop";

    /// <summary>What moves a pin, and the one file in src/ that may use it.</summary>
    private static readonly Dictionary<string, string> PinMovers = new()
    {
        ["GpioController"] = $"{DriversFolder}/Gpio/GpioLines.cs",
        ["TakeOutput"] = $"{DriversFolder}/Gpio/GpioHeartbeatLine.cs"
    };

    private string _base = "";

    /// <summary>A temporary folder for a planted tree, taken away after each test.</summary>
    [SetUp]
    public void MakeTheBase() => _base = TemporaryFolder.Make();

    /// <summary>Takes the planted tree away, when a test made one.</summary>
    [TearDown]
    public void DeleteTheBase() => TemporaryFolder.Remove(_base);

    /// <summary>In src/ only the loop's folder sends or stops a pulse.</summary>
    [Test]
    public void TheLoop_IsTheOnlyWriterOfPulses() =>
        AssertOnlyTheLoopCalls(PulsePort, ["SendPulse", "StopPulse"]);

    /// <summary>In src/ only the loop's folder makes an edge of the heartbeat.</summary>
    [Test]
    public void TheLoop_IsTheOnlyMakerOfEdges() => AssertOnlyTheLoopCalls(HeartbeatPort, ["MakeEdge"]);

    /// <summary>
    /// A call outside the loop is named with its line, made plainly, through a null check or handed on as a delegate.
    /// A declaration of the member, the port only passed on, the name in a comment or a string, a test's own call and
    /// one in the loop aren't.
    /// </summary>
    [Test]
    public void ACallOutsideTheLoop_IsNamed()
    {
        Plant(PulsePort, "interface IPulseOutput\n{\n    void SendPulse(int width);\n    void StopPulse();\n}");
        Plant($"{DriversFolder}/Motors/HeadDriver.cs",
            """
            class HeadDriver
            {
                void Aim(IPulseOutput pan) => pan.SendPulse(1);
                void StopAsync(IPulseOutput pan) => pan?.StopPulse();
                System.Action HandOn(IPulseOutput pan) => pan.StopPulse;
            }
            """);
        Plant("src/Nagwag.Devices.Service/Head/Ports.cs", "class Ports { void M(Pan p) => p.StopPulse(); }");
        Plant($"{LoopFolder}/HeadLoop.cs", "class HeadLoop { void M(IPulseOutput pan) => pan.SendPulse(1); }");
        Plant($"{DriversFolder}/Motors/Hardware/Pwm/Adapter.cs",
            "class Adapter : IPulseOutput { public void SendPulse(int w) { } void IPulseOutput.StopPulse() { } }");
        Plant($"{DriversFolder}/Motors/Quiet.cs",
            "// StopPulse()\nclass Quiet { string s = \"SendPulse\"; object M(IPulseOutput pan) => new Loop(pan); }");
        Plant("tests/Nagwag.A.Tests/T.cs", "class T { void M(IPulseOutput pan) => pan.StopPulse(); }");

        Assert.That(FindCallsOutsideTheLoop(CSharpFiles.In(_base), PulsePort),
            Is.EqualTo(new[]
            {
                $"{DriversFolder}/Motors/HeadDriver.cs:3 calls SendPulse",
                $"{DriversFolder}/Motors/HeadDriver.cs:4 calls StopPulse",
                $"{DriversFolder}/Motors/HeadDriver.cs:5 calls StopPulse",
                "src/Nagwag.Devices.Service/Head/Ports.cs:1 calls StopPulse"
            }));
    }

    /// <summary>
    /// An edge made outside the loop is named the same way, by the reader of the temperatures and as a delegate in the
    /// driver. The driver that only passes the port on, the pretend switch and the loop aren't.
    /// </summary>
    [Test]
    public void AnEdgeMadeOutsideTheLoop_IsNamed()
    {
        Plant(HeartbeatPort, "interface IHeartbeatLine { void MakeEdge(); }");
        Plant($"{DriversFolder}/Motors/HeadDriver.cs",
            """
            class HeadDriver
            {
                object PassOn(IHeartbeatLine heartbeat) => new HeadLoop(heartbeat); // MakeEdge()
                System.Action HandOn(IHeartbeatLine heartbeat) => heartbeat.MakeEdge;
            }
            """);
        Plant($"{DriversFolder}/Motors/Temperature/TemperatureReader.cs",
            "class TemperatureReader { void M(IHeartbeatLine heartbeat) => heartbeat.MakeEdge(); }");
        Plant($"{LoopFolder}/HeadLoop.cs", "class HeadLoop { void M(IHeartbeatLine line) => line.MakeEdge(); }");
        Plant("src/Nagwag.Devices.Emulators/Head/PretendSupplySwitch.cs",
            "class PretendSupplySwitch : IHeartbeatLine { public void MakeEdge() { } }");

        Assert.That(FindCallsOutsideTheLoop(CSharpFiles.In(_base), HeartbeatPort),
            Is.EquivalentTo(new[]
            {
                $"{DriversFolder}/Motors/HeadDriver.cs:4 calls MakeEdge",
                $"{DriversFolder}/Motors/Temperature/TemperatureReader.cs:1 calls MakeEdge"
            }));
    }

    /// <summary>In src/ only the pins' owner has a controller, and only the heartbeat takes an output.</summary>
    [Test]
    public void TheHeartbeat_IsTheOnlyTakerOfAnOutput()
    {
        var used = PinMovers
            .Where(mover => CSharpFiles.All.Any(file =>
                file.Path == mover.Value && CallsIn(file, [mover.Key]).Any()))
            .Select(mover => mover.Key);

        Assert.Multiple(() =>
        {
            Assert.That(used, Is.EquivalentTo(PinMovers.Keys), "each used where it belongs");
            Assert.That(FindOtherPinMovers(CSharpFiles.All), Is.Empty);
        });
    }

    /// <summary>
    /// A second taker or controller is named, beside the pins' owner and elsewhere. The owner, the heartbeat, a comment
    /// and a test aren't.
    /// </summary>
    [Test]
    public void AnOutputOrAControllerTakenElsewhere_IsNamed()
    {
        Plant($"{DriversFolder}/Gpio/GpioLines.cs",
            "class GpioLines { GpioController? c; System.Action<PinValue> TakeOutput(int pin) => null!; }");
        Plant($"{DriversFolder}/Gpio/GpioHeartbeatLine.cs",
            "class GpioHeartbeatLine { void M(GpioLines pins) => pins.TakeOutput(8); }");
        Plant($"{DriversFolder}/Gpio/SecondHand.cs",
            "class SecondHand { void M(GpioLines pins) => pins.TakeOutput(8)(PinValue.High); }");
        Plant($"{DriversFolder}/Gpio/OwnController.cs",
            "class OwnController { object M() => new GpioController(); } // TakeOutput(8)");
        Plant($"{DriversFolder}/Motors/SecondHand.cs",
            "class SecondHand { object M(GpioLines pins) => pins.TakeOutput(8); }");
        Plant("tests/Nagwag.A.Tests/T.cs", "class T { void M(GpioLines pins) => pins.TakeOutput(8); }");

        Assert.That(FindOtherPinMovers(CSharpFiles.In(_base)),
            Is.EquivalentTo(new[]
            {
                $"{DriversFolder}/Gpio/SecondHand.cs:1 uses TakeOutput",
                $"{DriversFolder}/Gpio/OwnController.cs:1 uses GpioController",
                $"{DriversFolder}/Motors/SecondHand.cs:1 uses TakeOutput"
            }));
    }

    /// <summary>Writes a file, and its folder, into this test's own planted tree.</summary>
    private void Plant(string relativePath, string content) =>
        HardwareLibrariesTests.Plant(_base, relativePath, content);

    /// <summary>
    /// Holds that no file outside the loop's folder calls this port. The scan must find these members in the port and
    /// a call of each in the loop, so it can't pass by reading nothing.
    /// </summary>
    private static void AssertOnlyTheLoopCalls(string port, string[] expected)
    {
        var members = MembersOf(CSharpFiles.All, port);
        var inTheLoop = CSharpFiles.All.Where(file => IsInsideAny(file.Path, [LoopFolder]))
            .SelectMany(file => CallsIn(file, members)).Select(call => call.Member).Distinct();

        Assert.Multiple(() =>
        {
            Assert.That(members, Is.EquivalentTo(expected), "the port's members");
            Assert.That(inTheLoop, Is.EquivalentTo(expected), "the ones the loop calls");
            Assert.That(FindCallsOutsideTheLoop(CSharpFiles.All, port), Is.Empty);
        });
    }

    /// <summary>The names of this port's members, read from its own file.</summary>
    private static HashSet<string> MembersOf(IReadOnlyList<CSharpFiles.CSharpFile> files, string port) =>
        files.Where(file => file.Path == port)
            .SelectMany(file => file.Root.DescendantNodes().OfType<MethodDeclarationSyntax>())
            .Select(method => method.Identifier.ValueText)
            .ToHashSet();

    /// <summary>Each call of this port's members in src/ and outside the loop's folder, with its line.</summary>
    private static List<string> FindCallsOutsideTheLoop(IReadOnlyList<CSharpFiles.CSharpFile> files, string port)
    {
        var members = MembersOf(files, port);

        return files
            .Where(file => IsInsideAny(file.Path, [RepositoryFiles.SourceFolder]) &&
                           !IsInsideAny(file.Path, [LoopFolder]))
            .SelectMany(file => CallsIn(file, members).Select(call => $"{file.Path}:{call.Line} calls {call.Member}"))
            .ToList();
    }

    /// <summary>Each use in src/ of what moves a pin, outside the one file that may.</summary>
    private static List<string> FindOtherPinMovers(IReadOnlyList<CSharpFiles.CSharpFile> files) =>
        files.Where(file => IsInsideAny(file.Path, [RepositoryFiles.SourceFolder]))
            .SelectMany(file => CallsIn(file, NamesKeptFrom(file.Path))
                .Select(call => $"{file.Path}:{call.Line} uses {call.Member}"))
            .ToList();

    /// <summary>The names this file may not use.</summary>
    private static HashSet<string> NamesKeptFrom(string path) =>
        PinMovers.Where(mover => mover.Value != path).Select(mover => mover.Key).ToHashSet();

    /// <summary>
    /// Every mention of one of these names in code that isn't its declaration, so a member handed on as a delegate
    /// counts as a call too. It reads names, not types, so nothing else in src/ may share them.
    /// </summary>
    private static IEnumerable<(string Member, int Line)> CallsIn(CSharpFiles.CSharpFile file,
        HashSet<string> members) =>
        file.Root.DescendantTokens()
            .Where(token => token.IsKind(SyntaxKind.IdentifierToken) && members.Contains(token.ValueText) &&
                            token.Parent is not MethodDeclarationSyntax)
            .Select(token => (token.ValueText, token.GetLocation().GetLineSpan().StartLinePosition.Line + 1));
}

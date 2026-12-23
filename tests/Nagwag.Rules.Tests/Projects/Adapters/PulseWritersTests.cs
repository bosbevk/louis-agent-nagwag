using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Nagwag.Rules.Tests.Layout;
using static Nagwag.Rules.Tests.Projects.Adapters.AdapterFolders;

namespace Nagwag.Rules.Tests.Projects.Adapters;

/// <summary>
/// Keeps a motor's pulse in one pair of hands: only the head's loop sends one or stops one. A second writer could start
/// a pulse the loop believes is off.
/// </summary>
public sealed class PulseWritersTests
{
    /// <summary>The port whose every member changes a motor's pulse.</summary>
    private const string Port = $"{DriversFolder}/Motors/Hardware/IPulseOutput.cs";

    /// <summary>The one folder whose files may call it.</summary>
    private const string LoopFolder = $"{DriversFolder}/Motors/Loop";

    private string _base = "";

    /// <summary>A temporary folder for a planted tree, taken away after each test.</summary>
    [SetUp]
    public void MakeTheBase() => _base = TemporaryFolder.Make();

    /// <summary>Takes the planted tree away, when a test made one.</summary>
    [TearDown]
    public void DeleteTheBase() => TemporaryFolder.Remove(_base);

    /// <summary>
    /// In src/ only the loop's folder calls a member of the pulse's port. The scan must find members in the port and
    /// their calls in the loop, so it can't pass by reading nothing.
    /// </summary>
    [Test]
    public void TheLoop_IsTheOnlyWriterOfPulses()
    {
        var members = MembersOf(CSharpFiles.All);
        var inTheLoop = CSharpFiles.All.Where(file => IsInsideAny(file.Path, [LoopFolder]))
            .SelectMany(file => CallsIn(file, members)).Select(call => call.Member).Distinct();

        Assert.Multiple(() =>
        {
            Assert.That(members, Is.EquivalentTo(new[] { "SendPulse", "StopPulse" }));
            Assert.That(inTheLoop, Is.Not.Empty, "The loop calls none of them.");
            Assert.That(FindCallsOutsideTheLoop(CSharpFiles.All), Is.Empty);
        });
    }

    /// <summary>
    /// A call outside the loop is named with its line, made plainly, through a null check or handed on as a delegate.
    /// A declaration of the member, the port only passed on, the name in a comment or a string, a test's own call and
    /// one in the loop aren't.
    /// </summary>
    [Test]
    public void ACallOutsideTheLoop_IsNamed()
    {
        Plant(Port, "interface IPulseOutput\n{\n    void SendPulse(int width);\n    void StopPulse();\n}");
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

        Assert.That(FindCallsOutsideTheLoop(CSharpFiles.In(_base)),
            Is.EqualTo(new[]
            {
                $"{DriversFolder}/Motors/HeadDriver.cs:3 calls SendPulse",
                $"{DriversFolder}/Motors/HeadDriver.cs:4 calls StopPulse",
                $"{DriversFolder}/Motors/HeadDriver.cs:5 calls StopPulse",
                "src/Nagwag.Devices.Service/Head/Ports.cs:1 calls StopPulse"
            }));
    }

    /// <summary>Writes a file, and its folder, into this test's own planted tree.</summary>
    private void Plant(string relativePath, string content) =>
        HardwareLibrariesTests.Plant(_base, relativePath, content);

    /// <summary>The names of the port's members, read from its own file.</summary>
    private static HashSet<string> MembersOf(IReadOnlyList<CSharpFiles.CSharpFile> files) =>
        files.Where(file => file.Path == Port)
            .SelectMany(file => file.Root.DescendantNodes().OfType<MethodDeclarationSyntax>())
            .Select(method => method.Identifier.ValueText)
            .ToHashSet();

    /// <summary>Each call of the port's members in src/ and outside the loop's folder, with its line.</summary>
    private static List<string> FindCallsOutsideTheLoop(IReadOnlyList<CSharpFiles.CSharpFile> files)
    {
        var members = MembersOf(files);

        return files
            .Where(file => IsInsideAny(file.Path, [RepositoryFiles.SourceFolder]) &&
                           !IsInsideAny(file.Path, [LoopFolder]))
            .SelectMany(file => CallsIn(file, members).Select(call => $"{file.Path}:{call.Line} calls {call.Member}"))
            .ToList();
    }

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

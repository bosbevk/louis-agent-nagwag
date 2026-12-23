using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Nagwag.Rules.Tests.Layout;
using Nagwag.Rules.Tests.Projects.Adapters;

namespace Nagwag.Rules.Tests.Hardware;

/// <summary>
/// Keeps what every bench case shares away from the drivers, the service and other processes: a name in the runner's
/// <c>Bench/</c> folder, or in any folder below it, is on a short list or it is named here.
/// </summary>
/// <remarks>
/// An allow-list, so a driver nobody has written yet is kept out too. It reads names, never what they mean, so it
/// refuses each way of writing a name short that would hide where the name leads.
/// </remarks>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
public sealed class RunnerReachTests
{
    private const string Runner = "Nagwag.Devices.Drivers.IntegrationTests";
    private const string RunnerFolder = $"tests/{Runner}/";
    private const string SharedFolder = $"{RunnerFolder}Bench/";

    private const string Diagnostics = "System.Diagnostics";

    /// <summary>How the name of every type that starts or stops a process begins.</summary>
    private const string ProcessControl = $"{Diagnostics}.Process";

    private const string OffTheList = "isn't on the list of what Bench/ may reach";
    private const string OpensProcess = "opens Process by its short name; write the type out from its root";
    private const string Alias = "a using alias hides the name it stands for; write it from its root";
    private const string Relative = "is a relative name; write it from its root";
    private const string Global = "a global using reaches every file here; write it in the file that uses it";

    /// <summary>What a name may start with, a whole part at a time.</summary>
    private static readonly string[] Allowed =
    [
        "System", "Microsoft.Extensions", "NUnit", "Nagwag.Devices.Contract", "LouisAgent.Choices", $"{Runner}.Bench"
    ];

    /// <summary>
    /// What stays out though it sits under System: a board's pins and ports, a call into a native library, and a type
    /// loaded without its name.
    /// </summary>
    private static readonly string[] Refused =
    [
        "System.Device", "System.IO.Ports", "System.Runtime.InteropServices", "System.Reflection",
        "System.Runtime.Loader"
    ];

    /// <summary>The first part of a name written out in full.</summary>
    private static readonly string[] Roots =
        ["System", "Microsoft", "Nagwag", "LouisAgent", "ModelContextProtocol", "NUnit"];

    private string _base = "";

    /// <summary>Plants a driver, a tool gate and a bench rig, whose namespaces a name in Bench/ may lead to.</summary>
    [SetUp]
    public void MakeTheBase()
    {
        _base = TemporaryFolder.Make();
        Plant("src/Nagwag.Devices.Drivers/Presence/PresenceSensorDriver.cs",
            "namespace Nagwag.Devices.Drivers.Presence;\npublic class PresenceSensorDriver { }");
        Plant("src/Nagwag.Devices.Service/Gate/ToolGate.cs",
            "namespace Nagwag.Devices.Service.Gate;\npublic class ToolGate { }");
        PlantInRunner("Presence/Bench/PresenceRig.cs", "using Nagwag.Devices.Drivers.Presence;");
    }

    /// <summary>Takes the planted tree away.</summary>
    [TearDown]
    public void DeleteTheBase() => TemporaryFolder.Remove(_base);

    /// <summary>Every name in the real Bench/, and in every folder below it, is on the list.</summary>
    [Test]
    public void TheRunnersSharedFolders_NameOnlyWhatTheyMayReach() =>
        Assert.That(FindNamesPastTheWall(CSharpFiles.All), Is.Empty);

    /// <summary>No file of the runner's project has a global using, which reaches into Bench/ from anywhere.</summary>
    [Test]
    public void TheRunnersProject_HasNoGlobalUsing() => Assert.That(FindGlobalUsings(CSharpFiles.All), Is.Empty);

    /// <summary>The wall reads the real gate, so it can't pass by reading nothing.</summary>
    [Test]
    public void TheScan_ReadsTheBenchFolder() =>
        Assert.That(FindSharedFiles(CSharpFiles.All).Select(file => file.Path),
            Does.Contain($"{SharedFolder}BenchGate.cs"));

    /// <summary>The search for a global using reads past Bench/, to the runner's other tests.</summary>
    [Test]
    public void TheScan_ReadsTheRunnersWholeProject() =>
        Assert.That(FindRunnerFiles(CSharpFiles.All).Select(file => file.Path),
            Does.Contain($"{RunnerFolder}Camera/Hardware/Rpicam/RpicamCameraHardwareTests.cs"));

    /// <summary>A relative name is held against the real namespaces, the service's and the drivers' too.</summary>
    [Test]
    public void TheNamespaceSet_HoldsTheServicesAndTheDrivers() =>
        Assert.That(ReadNamespaces(CSharpFiles.All),
            Is.SupersetOf(new[] { "Nagwag.Devices.Service.Gate", "Nagwag.Devices.Drivers.Presence" }));

    /// <summary>
    /// A using of anything off the list is named, in Bench/ and in a folder below it. A name that only starts the same
    /// as one on the list is off it.
    /// </summary>
    [TestCase("Bench/Rig.cs", "Nagwag.Devices.Drivers.Presence")]
    [TestCase("Bench/Rig.cs", "Nagwag.Devices.Service.Messages.Gate")]
    [TestCase("Bench/Cases/Rig.cs", "Nagwag.Devices.Service.Messages.Gate.Holes")]
    [TestCase("Bench/Rig.cs", "LouisAgent.Abstractions.Messages")]
    [TestCase("Bench/Rig.cs", $"{Runner}.Camera.Bench")]
    [TestCase("Bench/Rig.cs", $"{Runner}.Benches")]
    [TestCase("Bench/Rig.cs", "Iot.Device.Gpio")]
    [TestCase("Bench/Rig.cs", "System.Runtime.InteropServices")]
    [TestCase("Bench/Cases/Rig.cs", "System.Reflection")]
    public void AUsingOffTheList_IsNamed(string file, string name)
    {
        PlantInRunner(file, $"using {name};");

        Assert.That(FindNamesPastTheWall(), Is.EqualTo(new[] { $"{RunnerFolder}{file}:1: {name} {OffTheList}" }));
    }

    /// <summary>The three namespaces that tell which board this is are off the list, in BoardMark/ too.</summary>
    [Test]
    public void TheBoardsReader_IsNamedInBoardMarkToo()
    {
        PlantInRunner("Bench/BoardMark/MarkedBoard.cs",
            """
            using Nagwag.Devices.Drivers.Board;
            using Nagwag.Devices.Drivers.Board.Hardware;
            using Nagwag.Devices.Drivers.Board.Hardware.Proc;
            """);

        Assert.That(FindNamesPastTheWall(),
            Is.EqualTo(new[]
            {
                $"{SharedFolder}BoardMark/MarkedBoard.cs:1: Nagwag.Devices.Drivers.Board {OffTheList}",
                $"{SharedFolder}BoardMark/MarkedBoard.cs:2: Nagwag.Devices.Drivers.Board.Hardware {OffTheList}",
                $"{SharedFolder}BoardMark/MarkedBoard.cs:3: Nagwag.Devices.Drivers.Board.Hardware.Proc {OffTheList}"
            }));
    }

    /// <summary>A name off the list written out in code is named, with global:: in front or not.</summary>
    [TestCase("Bench/Rig.cs", "System.Device.Gpio.PinMode")]
    [TestCase("Bench/Rig.cs", "System.IO.Ports.SerialPort")]
    [TestCase("Bench/Ownership/Rig.cs", "System.Diagnostics.Process")]
    [TestCase("Bench/Ownership/Rig.cs", "System.Diagnostics.ProcessStartInfo")]
    [TestCase("Bench/Rig.cs", "System.Runtime.InteropServices.NativeLibrary")]
    [TestCase("Bench/Ownership/Rig.cs", "System.Runtime.Loader.AssemblyLoadContext")]
    [TestCase("Bench/Cases/Rig.cs", "Nagwag.Devices.Service.Hosting.Qualification.QualificationOptions")]
    [TestCase("Bench/Rig.cs", "global::Nagwag.Devices.Drivers.Presence.PresenceSensorDriver")]
    public void ANameOffTheListInCode_IsNamed(string file, string written)
    {
        PlantInRunner(file, "", $"{written} planted;");

        string name = written.Replace("global::", "");
        Assert.That(FindNamesPastTheWall(), Is.EqualTo(new[] { $"{RunnerFolder}{file}:5: {name} {OffTheList}" }));
    }

    /// <summary>A using of System.Diagnostics is named, since Process could then be written alone.</summary>
    [Test]
    public void AUsingOfDiagnostics_IsNamed()
    {
        PlantInRunner("Bench/Ownership/Rig.cs", "using System.Diagnostics;", "Process[] all = Process.GetProcesses();");

        Assert.That(FindNamesPastTheWall(),
            Is.EqualTo(new[] { $"{SharedFolder}Ownership/Rig.cs:1: {Diagnostics} {OpensProcess}" }));
    }

    /// <summary>Any using alias is named, since one of an allowed namespace leads to what is refused in it.</summary>
    [Test]
    public void AUsingAlias_IsNamed()
    {
        PlantInRunner("Bench/Rig.cs", "using I = System.IO;", "I.Ports.SerialPort planted;");

        Assert.That(FindNamesPastTheWall(), Is.EqualTo(new[] { $"{SharedFolder}Rig.cs:1: {Alias}" }));
    }

    /// <summary>
    /// A name that starts partway, which C# reads from the namespaces around the file, is named. The runner sits inside
    /// the drivers' namespace, so each of these leads somewhere there.
    /// </summary>
    [TestCase("Presence.Bench.PresenceRig")]
    [TestCase("Drivers.Presence.PresenceSensorDriver")]
    [TestCase("Service.Gate.ToolGate")]
    public void ARelativeName_IsNamed(string name)
    {
        PlantInRunner("Bench/Rig.cs", "", $"{name} planted;");

        Assert.That(FindNamesPastTheWall(), Is.EqualTo(new[] { $"{SharedFolder}Rig.cs:5: {name} {Relative}" }));
    }

    /// <summary>A using below the namespace line may be relative with one part alone, and is named as well.</summary>
    [Test]
    public void ARelativeUsing_IsNamed()
    {
        Plant($"{SharedFolder}Rig.cs", $"namespace {Runner}.Bench;\nusing Presence;\nclass Rig {{ }}");

        Assert.That(FindNamesPastTheWall(), Is.EqualTo(new[] { $"{SharedFolder}Rig.cs:2: Presence {OffTheList}" }));
    }

    /// <summary>What the shared folders may reach passes, by a using or written out.</summary>
    [Test]
    public void WhatTheFoldersMayReach_Passes()
    {
        PlantInRunner("Bench/Cases/Rig.cs",
            $"""
             using System.Runtime.CompilerServices;
             using LouisAgent.Choices;
             using Microsoft.Extensions.Time.Testing;
             using NUnit.Framework;
             using Nagwag.Devices.Contract.Camera;
             using {Runner}.Bench.Ownership;
             """,
            """
            bool isThere = System.IO.File.Exists("/proc/1/status");
            System.Diagnostics.UnreachableException never;
            BenchPart part = BenchPart.Camera;
            """);

        Assert.That(FindNamesPastTheWall(), Is.Empty);
    }

    /// <summary>Only Bench/ is held to the list: a part's own bench folder may name the service and a driver.</summary>
    [TestCase("Camera/Bench/Rig.cs")]
    [TestCase("Presence/Bench/Rig.cs")]
    [TestCase("Benches/Rig.cs")]
    public void AFileOutsideBench_IsNotHeldToTheList(string file)
    {
        PlantInRunner(file, "using Nagwag.Devices.Service.Gate;",
            "Nagwag.Devices.Drivers.Presence.PresenceSensorDriver planted;");

        Assert.That(FindNamesPastTheWall(), Is.Empty);
    }

    /// <summary>A name in a comment or a string is no use of it.</summary>
    [Test]
    public void ANameInACommentOrAString_IsNoUse()
    {
        PlantInRunner("Bench/Rig.cs", "// using Nagwag.Devices.Drivers.Presence;",
            "/// <see cref=\"Service.Gate.ToolGate\"/>\n    string planted = \"System.Diagnostics.Process\";");

        Assert.That(FindNamesPastTheWall(), Is.Empty);
    }

    /// <summary>A global using anywhere in the runner's project is named, whatever it opens and however.</summary>
    [TestCase("Camera/Bench/Rig.cs", "global using Nagwag.Devices.Drivers.Presence;")]
    [TestCase("Presence/Bench/Rig.cs", "global using static Nagwag.Devices.Drivers.Presence.PresenceSensorDriver;")]
    [TestCase("Presence/Bench/Rig.cs", "global using P = Nagwag.Devices.Drivers.Presence;")]
    [TestCase("Usings.cs", "global using System.Text;")]
    public void AGlobalUsingInTheRunnersProject_IsNamed(string file, string directive)
    {
        PlantInRunner(file, directive);

        Assert.That(FindGlobalUsings(CSharpFiles.In(_base)),
            Is.EqualTo(new[] { $"{RunnerFolder}{file}:1: {Global}" }));
    }

    /// <summary>A plain using passes, and so do the words in a comment or a string, and another project's.</summary>
    [Test]
    public void WhatIsNoGlobalUsingOfTheRunners_Passes()
    {
        PlantInRunner("Camera/Bench/Rig.cs", "using Nagwag.Devices.Drivers.Presence;",
            "string planted = \"global using System.Text;\"; // global using System.Text;");
        Plant("tests/Nagwag.Devices.Drivers.Tests/Usings.cs", "global using Nagwag.Devices.Drivers.Presence;");

        Assert.That(FindGlobalUsings(CSharpFiles.In(_base)), Is.Empty);
    }

    /// <summary>What the planted tree's Bench/ names past the wall.</summary>
    private List<string> FindNamesPastTheWall() => FindNamesPastTheWall(CSharpFiles.In(_base));

    /// <summary>Each name in Bench/ or below it that the wall refuses, with its place and why.</summary>
    private static List<string> FindNamesPastTheWall(IReadOnlyList<CSharpFiles.CSharpFile> files)
    {
        var namespaces = ReadNamespaces(files);

        // A using written from its root is read as a using and as a name too, so what is said twice is kept once.
        return FindSharedFiles(files)
            .SelectMany(file => FindUsingDefects(file).Concat(FindNameDefects(file, namespaces)))
            .Distinct().ToList();
    }

    /// <summary>What is wrong with a file's usings, each with its place.</summary>
    private static IEnumerable<string> FindUsingDefects(CSharpFiles.CSharpFile file) =>
        from directive in file.Root.DescendantNodes().OfType<UsingDirectiveSyntax>()
        let defect = FindDefect(directive)
        where defect is not null
        select $"{BenchGateProofTests.FindPlace(file, directive)}: {defect}";

    /// <summary>What is wrong with one using, or nothing.</summary>
    private static string? FindDefect(UsingDirectiveSyntax directive)
    {
        if (directive.Alias is not null) return Alias;

        // A using may be relative with one part alone, so its name is held to the list whatever it starts with.
        string opened = ReadNames(directive.NamespaceOrType).First().Dotted;
        if (opened == Diagnostics) return $"{opened} {OpensProcess}";

        return IsOnTheList(opened) ? null : $"{opened} {OffTheList}";
    }

    /// <summary>What is wrong with the names written in a file, each with its place.</summary>
    private static IEnumerable<string> FindNameDefects(CSharpFiles.CSharpFile file, HashSet<string> namespaces) =>
        from name in ReadNames(file.Root)
        let defect = FindDefect(name.Dotted, name.At, namespaces)
        where defect is not null
        select $"{BenchGateProofTests.FindPlace(file, name.At)}: {name.Dotted} {defect}";

    /// <summary>What is wrong with one name, or nothing.</summary>
    private static string? FindDefect(string dotted, SyntaxNode at, HashSet<string> namespaces)
    {
        string first = dotted.Split('.')[0];
        if (Roots.Contains(first)) return IsOnTheList(dotted) ? null : OffTheList;

        // A name with a dot that leads to no namespace starts at a type or a member, so it hides nothing.
        bool isRelative = first != dotted &&
                          ReadNamespacesAround(at).Any(around => namespaces.Contains($"{around}.{first}"));
        return isRelative ? Relative : null;
    }

    /// <summary>Whether Bench/ may reach this name.</summary>
    private static bool IsOnTheList(string name) =>
        Allowed.Any(allowed => IsIn(allowed, name)) && !Refused.Any(refused => IsIn(refused, name)) &&
        !name.StartsWith(ProcessControl, StringComparison.Ordinal);

    /// <summary>Whether this name is the outer one or starts inside it, a whole part at a time.</summary>
    private static bool IsIn(string outer, string name) =>
        name == outer || name.StartsWith($"{outer}.", StringComparison.Ordinal);

    /// <summary>Every name below this node, whole, and where it starts. A comment or a string holds none.</summary>
    private static IEnumerable<(string Dotted, SyntaxNode At)> ReadNames(SyntaxNode node)
    {
        var tokens = node.DescendantTokens().ToList();
        for (int at = 0; at < tokens.Count; at++)
        {
            // A name after a dot is part of the one before it.
            bool isPart = at > 0 && tokens[at - 1].IsKind(SyntaxKind.DotToken);
            if (isPart || !tokens[at].IsKind(SyntaxKind.IdentifierToken)) continue;

            yield return (HardwareLibrariesTests.ReadDottedName(tokens, at), tokens[at].Parent!);
        }
    }

    /// <summary>The place of each global using in the runner's project.</summary>
    private static List<string> FindGlobalUsings(IReadOnlyList<CSharpFiles.CSharpFile> files) =>
        FindRunnerFiles(files)
            .SelectMany(file => file.Root.DescendantNodes().OfType<UsingDirectiveSyntax>()
                .Where(directive => directive.GlobalKeyword.IsKind(SyntaxKind.GlobalKeyword))
                .Select(directive => $"{BenchGateProofTests.FindPlace(file, directive)}: {Global}"))
            .ToList();

    /// <summary>The files the list is held to: those in the runner's Bench/ and in every folder below it.</summary>
    private static IEnumerable<CSharpFiles.CSharpFile> FindSharedFiles(IEnumerable<CSharpFiles.CSharpFile> files) =>
        files.Where(file => file.Path.StartsWith(SharedFolder, StringComparison.Ordinal));

    /// <summary>Every file of the runner's project.</summary>
    private static IEnumerable<CSharpFiles.CSharpFile> FindRunnerFiles(IEnumerable<CSharpFiles.CSharpFile> files) =>
        files.Where(file => file.Path.StartsWith(RunnerFolder, StringComparison.Ordinal));

    /// <summary>Every namespace these files declare, and each one above it.</summary>
    private static HashSet<string> ReadNamespaces(IReadOnlyList<CSharpFiles.CSharpFile> files) =>
        files.SelectMany(file => file.Root.DescendantNodes().OfType<BaseNamespaceDeclarationSyntax>())
            .SelectMany(ReadNamespacesAround).ToHashSet();

    /// <summary>The namespace this stands in or declares, then each one above it.</summary>
    private static IEnumerable<string> ReadNamespacesAround(SyntaxNode node)
    {
        var declared = node.AncestorsAndSelf().OfType<BaseNamespaceDeclarationSyntax>().FirstOrDefault();
        string[] parts = declared is null ? [] : NamespaceFolderTests.ReadFullName(declared).Split('.');

        return Enumerable.Range(0, parts.Length).Select(dropped => string.Join('.', parts.SkipLast(dropped)));
    }

    /// <summary>
    /// Plants a file of the runner's project in its folder's namespace, with these usings from line 1. With one line of
    /// them, the code is on line 5.
    /// </summary>
    private void PlantInRunner(string file, string usings, string code = "")
    {
        string name = string.Join('.', file.Split('/').SkipLast(1).Prepend(Runner));

        Plant($"{RunnerFolder}{file}", $"{usings}\nnamespace {name};\nclass Planted\n{{\n    {code}\n}}");
    }

    /// <summary>Writes a file of the planted tree.</summary>
    private void Plant(string path, string text) => HardwareLibrariesTests.Plant(_base, path, text);
}

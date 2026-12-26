using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Nagwag.Rules.Tests.Layout;

namespace Nagwag.Rules.Tests.Hardware;

/// <summary>
/// Holds each part the bench gate lets through to the exception of record 0004 that covers it. A part under the fifth
/// also names its proof, one or two bench runs in the repository whose Cases table says Passed.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
public sealed class BenchGateProofTests
{
    private const string GateFolder = "tests/Nagwag.Devices.Drivers.IntegrationTests/Bench/";
    private const string GateFile = $"{GateFolder}BenchGate.cs";
    private const string RunsFolder = "hardware/eye/bench/";

    // The gate's own names are text here, since no test project references another.
    private const string EntryType = "AllowedPart";
    private const string ProofType = "BenchProof";
    private const string PartType = "BenchPart";
    private const string AllowanceType = "BenchAllowance";
    private const string FifthException = "ReSpeakerHat";

    // The fifth exception's parts that need one proof. Any other needs two, so a name nobody listed asks for more.
    private static readonly string[] PartsNeedingOneProof = ["Speaker"];

    // Each other exception, with the one part it covers.
    private static readonly Dictionary<string, string> OnlyPartOf = new()
    {
        ["RealCamera"] = "Camera",
        ["PirAndRadar"] = "Presence"
    };

    private const string IdentityRun = "2027-01-04-the-board-is-the-wm8960";
    private const string MuteRun = "2027-01-11-the-mute-cuts-the-microphones";
    private const string MixedRun = "2027-01-07-mixed";
    private const string IdentityProof = $"new BenchProof(\"{RunsFolder}{IdentityRun}\", \"B1\")";
    private const string MuteProof = $"new BenchProof(\"{RunsFolder}{MuteRun}\", \"M1\")";
    private const string ForSpeaker = "new AllowedPart(BenchPart.Speaker, BenchAllowance.ReSpeakerHat";
    private const string ForMicrophones = "new AllowedPart(BenchPart.Microphones, BenchAllowance.ReSpeakerHat";
    private const string PlainCamera = "new AllowedPart(BenchPart.Camera, BenchAllowance.RealCamera, [])";

    private const string CannotBeRead = "an entry in a shape this test can't read";
    private const string OutsideTheTable = "AllowedPart outside the gate's table, where this test can't read it";

    private string _base = "";

    /// <summary>Plants the two runs a fifth-exception entry may name, both Passed.</summary>
    [SetUp]
    public void MakeTheBase()
    {
        _base = TemporaryFolder.Make();
        PlantRun(IdentityRun, Case("B1", "Passed"));
        PlantRun(MuteRun, Case("M1", "Passed"));
    }

    /// <summary>Takes the planted tree away.</summary>
    [TearDown]
    public void DeleteTheBase() => TemporaryFolder.Remove(_base);

    /// <summary>
    /// Every entry of the real gate stands under its own exception, and a fifth-exception one has its proof in the
    /// repository.
    /// </summary>
    [Test]
    public void EveryFifthExceptionEntry_NamesItsPassedProof() =>
        Assert.That(FindDefects(RepositoryFiles.FindRoot()), Is.Empty);

    /// <summary>
    /// The scan reads the real gate's entries, and the exception it looks for is one the gate knows, so the test above
    /// can't pass on a wrong folder or an old name.
    /// </summary>
    [Test]
    public void TheScan_ReadsTheGatesTable()
    {
        var files = FindGateFiles(RepositoryFiles.FindRoot());
        var entries = files.SelectMany(ReadEntries).Select(entry => (entry.Part, entry.Allowance)).ToList();
        var exceptions = files.SelectMany(file => file.Root.DescendantNodes().OfType<EnumDeclarationSyntax>())
            .Where(found => found.Identifier.ValueText == AllowanceType)
            .SelectMany(found => found.Members.Select(member => member.Identifier.ValueText))
            .ToList();

        Assert.Multiple(() =>
        {
            Assert.That(entries, Does.Contain(("Camera", "RealCamera")));
            Assert.That(entries, Does.Contain(("Presence", "PirAndRadar")));
            Assert.That(exceptions, Does.Contain(FifthException));
        });
    }

    /// <summary>An entry whose proof isn't there, or isn't one Passed case, is named with what is wrong.</summary>
    [TestCase("hardware/eye/bench/2027-01-05-gone", "B1", "is no run folder in hardware/eye/bench/")]
    [TestCase("hardware/eye/2027-01-06-elsewhere", "B1", "is no run folder in hardware/eye/bench/")]
    [TestCase("hardware/eye/bench/../2027-01-06-elsewhere", "B1", "is no run folder in hardware/eye/bench/")]
    [TestCase($"{RunsFolder}{MixedRun}", "B1", "has case B1 as Failed, not Passed")]
    [TestCase($"{RunsFolder}{MixedRun}", "B2", "has case B2 as Inconclusive, not Passed")]
    [TestCase($"{RunsFolder}{MixedRun}", "B3", "has no single row for case B3")]
    [TestCase($"{RunsFolder}{MixedRun}", "B9", "has no single row for case B9")]
    public void AnEntryWithoutItsProof_IsNamed(string folder, string caseId, string defect)
    {
        PlantRun(MixedRun, Case("B1", "Failed"), Case("B2", "Inconclusive"), Case("B3", "Failed"),
            Case("B3", "Passed"), Case("B4", "Passed"));
        Write("hardware/eye/2027-01-06-elsewhere/README.md", Readme(Case("B1", "Passed")));
        PlantEntries($"{ForSpeaker}, [new BenchProof(\"{folder}\", \"{caseId}\")])");

        Assert.That(FindDefects(_base),
            Is.EqualTo(new[] { $"{GateFile}:5: Speaker names {folder}, which {defect}" }));
    }

    /// <summary>An entry that names no proof at all is named.</summary>
    [Test]
    public void AnEntryNamingNoProof_IsNamed()
    {
        PlantEntries($"{ForSpeaker}, [])");

        Assert.That(FindDefects(_base),
            Is.EqualTo(new[] { $"{GateFile}:5: Speaker needs proof from 1 run, and names 0" }));
    }

    /// <summary>The microphones need two proofs in two folders, so one, or one folder twice, is named.</summary>
    [Test]
    public void AMicrophonesEntryWithOneProof_IsNamed()
    {
        PlantRun(IdentityRun, Case("B1", "Passed"), Case("B2", "Passed"));
        PlantEntries(
            $"{ForMicrophones}, [{IdentityProof}])",
            $"{ForMicrophones}, [{IdentityProof}, new BenchProof(\"{RunsFolder}{IdentityRun}\", \"B2\")])",
            $"{ForMicrophones}, [{IdentityProof}, {MuteProof}])");

        Assert.That(FindDefects(_base),
            Is.EqualTo(new[]
            {
                $"{GateFile}:5: Microphones needs proof from 2 runs, and names 1",
                $"{GateFile}:6: Microphones needs proof from 2 runs, and names 1"
            }));
    }

    /// <summary>A part not listed as needing one proof needs two, so a new name never asks for less.</summary>
    [Test]
    public void AnUnlistedPartWithOneProof_IsNamed()
    {
        PlantEntries($"new AllowedPart(BenchPart.Mics, BenchAllowance.ReSpeakerHat, [{IdentityProof}])");

        Assert.That(FindDefects(_base),
            Is.EqualTo(new[] { $"{GateFile}:5: Mics needs proof from 2 runs, and names 1" }));
    }

    /// <summary>An exception covers no part but its own, and one this test doesn't know covers none.</summary>
    [TestCase("Microphones", "RealCamera", "Microphones is listed under RealCamera, which covers only Camera")]
    [TestCase("Camera", "PirAndRadar", "Camera is listed under PirAndRadar, which covers only Presence")]
    [TestCase("Speaker", "Unheard", "Speaker is listed under Unheard, an exception this test doesn't know")]
    public void APartUnderAnothersException_IsNamed(string part, string exception, string defect)
    {
        PlantEntries($"new AllowedPart(BenchPart.{part}, BenchAllowance.{exception}, [{IdentityProof}, {MuteProof}])");

        Assert.That(FindDefects(_base), Is.EqualTo(new[] { $"{GateFile}:5: {defect}" }));
    }

    /// <summary>A second list of entries is named, in the gate's own file or in any other below its folder.</summary>
    [TestCase("More.cs")]
    [TestCase("Deep/BenchGate.cs")]
    public void ASecondListOfEntries_IsNamed(string file)
    {
        PlantEntries(PlainCamera);
        string list = "static AllowedPart[] Parts = [new(BenchPart.Camera, BenchAllowance.RealCamera, [])];";
        Write($"{GateFolder}{file}", $"class More\n{{\n    {list}\n}}");

        Assert.That(FindDefects(_base), Is.EqualTo(new[] { $"{GateFolder}{file}:3: {OutsideTheTable}" }));
    }

    /// <summary>A second list beside the gate's own table is named, and so are two lists declared as one.</summary>
    [TestCase("static AllowedPart[] Table = [];\n    static AllowedPart[] More = [];", 4)]
    [TestCase("static AllowedPart[] Table = [], More = [];", 3)]
    public void ASecondListInTheGatesFile_IsNamed(string lists, int line)
    {
        Write(GateFile, $"class Gate\n{{\n    {lists}\n}}");

        Assert.That(FindDefects(_base), Is.EqualTo(new[] { $"{GateFile}:{line}: {OutsideTheTable}" }));
    }

    /// <summary>A table that isn't written out in place is named.</summary>
    [Test]
    public void ATableMadeElsewhere_IsNamed()
    {
        Write(GateFile, "class Gate\n{\n    static AllowedPart[] AllowedParts = Make();\n}");

        Assert.That(FindDefects(_base), Is.EqualTo(new[] { $"{GateFile}:3: {CannotBeRead}" }));
    }

    /// <summary>An entry written in a shape the scan can't read is named, never guessed or passed over.</summary>
    [TestCase($"{ForSpeaker}, [new BenchProof(Folder, \"B1\")])")]
    [TestCase($"{ForSpeaker}, [new BenchProof($\"{{Folder}}\", \"B1\")])")]
    [TestCase($"{ForSpeaker}, [new(\"hardware/eye/bench/a\", \"B1\")])")]
    [TestCase($"{ForSpeaker}, Proofs)")]
    [TestCase("new AllowedPart(BenchPart.Speaker, Fifth, [])")]
    [TestCase($"{PlainCamera} {{ Allowance = BenchAllowance.ReSpeakerHat }}")]
    [TestCase($"{PlainCamera} with {{ Allowance = BenchAllowance.ReSpeakerHat }}")]
    [TestCase("new(BenchPart.Speaker, BenchAllowance.ReSpeakerHat, [])")]
    [TestCase("new(BenchPart.Speaker, (BenchAllowance)2, [])")]
    [TestCase("new(BenchPart.Microphones, BenchAllowance.RealCamera, [])")]
    [TestCase("..More")]
    public void AnUnreadableEntry_IsNamed(string entry)
    {
        PlantEntries(entry);

        Assert.That(FindDefects(_base), Is.EqualTo(new[] { $"{GateFile}:5: {CannotBeRead}" }));
    }

    /// <summary>A speaker's entry with its Passed proof passes, and so do the two parts that need none.</summary>
    [Test]
    public void ASpeakerEntryWithAPassedProof_Passes()
    {
        PlantEntries(
            $"{ForSpeaker}, [{IdentityProof}])",
            PlainCamera,
            "new AllowedPart(BenchPart.Presence, BenchAllowance.PirAndRadar, [])");

        Assert.That(FindDefects(_base), Is.Empty);
    }

    /// <summary>Every C# file in the gate's folder or below it.</summary>
    private static List<CSharpFiles.CSharpFile> FindGateFiles(string root) =>
        CSharpFiles.In(root).Where(file => file.Path.StartsWith(GateFolder, StringComparison.Ordinal)).ToList();

    /// <summary>What is wrong with the gate's entries, each led by its file and line.</summary>
    private static List<string> FindDefects(string root)
    {
        var files = FindGateFiles(root);

        return files.SelectMany(FindEntriesOutsideTheTable)
            .Concat(files.SelectMany(ReadEntries).SelectMany(entry => FindDefects(root, entry)))
            .ToList();
    }

    /// <summary>What is wrong with one entry: its shape, its exception, or the proofs it needs.</summary>
    private static IEnumerable<string> FindDefects(string root, GateEntry entry)
    {
        if (entry is not { At: var at, Part: { } part, Allowance: { } allowance, Proofs: { } proofs })
            return [$"{entry.At}: {CannotBeRead}"];

        if (allowance == FifthException) return FindProofDefects(root, at, part, proofs);

        string listed = $"{at}: {part} is listed under {allowance}";
        if (!OnlyPartOf.TryGetValue(allowance, out string? only))
            return [$"{listed}, an exception this test doesn't know"];

        return part == only ? [] : [$"{listed}, which covers only {only}"];
    }

    /// <summary>What is wrong with the proofs of a part the fifth exception covers.</summary>
    private static IEnumerable<string> FindProofDefects(
        string root, string at, string part, IReadOnlyList<Proof> proofs)
    {
        int needed = PartsNeedingOneProof.Contains(part) ? 1 : 2;
        int named = proofs.Select(proof => proof.Folder).Distinct(StringComparer.Ordinal).Count();
        string runs = needed == 1 ? "run" : "runs";
        if (named < needed) return [$"{at}: {part} needs proof from {needed} {runs}, and names {named}"];

        return proofs.Select(proof => (proof.Folder, Defect: FindDefect(root, proof)))
            .Where(judged => judged.Defect is not null)
            .Select(judged => $"{at}: {part} names {judged.Folder}, which {judged.Defect}");
    }

    /// <summary>What keeps a proof from being one Passed case of a run in the repository, or nothing.</summary>
    private static string? FindDefect(string root, Proof proof)
    {
        if (!IsRunFolder(root, proof.Folder)) return $"is no run folder in {RunsFolder}";

        return BenchEvidenceRules.VerdictOf(Path.Combine(root, proof.Folder), proof.CaseId) switch
        {
            BenchEvidenceRules.Passed => null,
            null => $"has no single row for case {proof.CaseId}",
            var verdict => $"has case {proof.CaseId} as {verdict}, not {BenchEvidenceRules.Passed}"
        };
    }

    /// <summary>Whether this path is, letter for letter, one of the folders straight in the bench's runs.</summary>
    // The folders are listed and compared, since asking the disk would follow a ".." and, on Windows, ignore case.
    private static bool IsRunFolder(string root, string folder)
    {
        string runs = Path.Combine(root, RunsFolder);

        return Directory.Exists(runs) && Directory.EnumerateDirectories(runs)
            .Any(run => RepositoryFiles.PathFromRoot(root, run) == folder);
    }

    /// <summary>
    /// The gate's one table: the first field in the gate's own file that is an array of entries, declared by itself. No
    /// other file has one.
    /// </summary>
    private static VariableDeclarationSyntax? FindTable(CSharpFiles.CSharpFile file)
    {
        if (file.Path != GateFile) return null;

        return file.Root.DescendantNodes().OfType<FieldDeclarationSyntax>()
            .Select(field => field.Declaration)
            .FirstOrDefault(declared => declared.Variables.Count == 1 && IsArrayOfEntries(declared.Type));
    }

    /// <summary>Whether this is the type <c>AllowedPart[]</c>.</summary>
    private static bool IsArrayOfEntries(TypeSyntax type) =>
        type is ArrayTypeSyntax { ElementType: IdentifierNameSyntax element } &&
        element.Identifier.ValueText == EntryType;

    /// <summary>Each place that names an entry's type outside the table, where an entry could hide.</summary>
    private static IEnumerable<string> FindEntriesOutsideTheTable(CSharpFiles.CSharpFile file)
    {
        var table = FindTable(file);

        return file.Root.DescendantNodes().OfType<IdentifierNameSyntax>()
            .Where(name => name.Identifier.ValueText == EntryType)
            .Where(name => table is null || !name.Ancestors().Contains(table))
            .Select(name => $"{FindPlace(file, name)}: {OutsideTheTable}");
    }

    /// <summary>
    /// Every element of the table, whether or not it can be read. A table not written out in place is one that can't.
    /// </summary>
    private static IEnumerable<GateEntry> ReadEntries(CSharpFiles.CSharpFile file)
    {
        if (FindTable(file) is not { } table) return [];

        return table.Variables[0].Initializer?.Value is CollectionExpressionSyntax written
            ? written.Elements.Select(element => ReadEntry(FindPlace(file, element), element))
            : [new GateEntry(FindPlace(file, table), null, null, null)];
    }

    /// <summary>One entry's part, exception and proofs, each only where it is written plainly.</summary>
    private static GateEntry ReadEntry(string at, CollectionElementSyntax element) =>
        element is ExpressionElementSyntax { Expression: ObjectCreationExpressionSyntax made } &&
        Makes(made, EntryType) &&
        ReadArguments(made) is [var part, var allowance, var proofs]
            ? new GateEntry(at, ReadMember(part, PartType), ReadMember(allowance, AllowanceType), ReadProofs(proofs))
            : new GateEntry(at, null, null, null);

    /// <summary>The proofs of a list written out in place, or null when any of it can't be read.</summary>
    private static List<Proof>? ReadProofs(ExpressionSyntax list)
    {
        if (list is not CollectionExpressionSyntax written) return null;

        var proofs = written.Elements.Select(ReadProof).OfType<Proof>().ToList();
        return proofs.Count == written.Elements.Count ? proofs : null;
    }

    /// <summary>One proof, when it is written out by its type's name with two plain strings.</summary>
    private static Proof? ReadProof(CollectionElementSyntax element) =>
        element is ExpressionElementSyntax { Expression: ObjectCreationExpressionSyntax made } &&
        Makes(made, ProofType) &&
        ReadArguments(made) is [var folder, var caseId] &&
        ReadText(folder) is { } folderText &&
        ReadText(caseId) is { } caseText
            ? new Proof(folderText, caseText)
            : null;

    /// <summary>The arguments given by place alone, or none when a name or an initializer could change them.</summary>
    private static List<ExpressionSyntax> ReadArguments(ObjectCreationExpressionSyntax made)
    {
        var arguments = made.ArgumentList?.Arguments ?? default;
        bool isPlain = made.Initializer is null && arguments.All(argument => argument.NameColon is null);

        return isPlain ? arguments.Select(argument => argument.Expression).ToList() : [];
    }

    /// <summary>The member's name in <c>Type.Member</c>, or null for any other way of writing it.</summary>
    private static string? ReadMember(ExpressionSyntax value, string type) =>
        value is MemberAccessExpressionSyntax { Expression: IdentifierNameSyntax owner } access &&
        owner.Identifier.ValueText == type
            ? access.Name.Identifier.ValueText
            : null;

    /// <summary>The text of one plain string literal, or null for anything else.</summary>
    internal static string? ReadText(ExpressionSyntax value) =>
        value is LiteralExpressionSyntax literal && literal.IsKind(SyntaxKind.StringLiteralExpression)
            ? literal.Token.ValueText
            : null;

    /// <summary>Whether this makes the type of this name, with or without its namespace.</summary>
    private static bool Makes(ObjectCreationExpressionSyntax made, string type) =>
        made.Type.DescendantTokens().Last().ValueText == type;

    /// <summary>The file and the line where this stands.</summary>
    internal static string FindPlace(CSharpFiles.CSharpFile file, SyntaxNode node) =>
        $"{file.Path}:{CSharpFiles.CSharpFile.FindLine(node.GetLocation())}";

    /// <summary>Plants a gate whose table holds these entries, the first of them on line 5.</summary>
    private void PlantEntries(params string[] entries)
    {
        string table = string.Join(",\n", entries);

        Write(GateFile,
            $"class Gate\n{{\n    static readonly AllowedPart[] AllowedParts =\n    [\n{table}\n    ];\n}}");
    }

    /// <summary>Plants a bench run whose Cases table holds these rows.</summary>
    private void PlantRun(string name, params string[] rows) =>
        Write($"{RunsFolder}{name}/README.md", Readme(rows));

    /// <summary>A run's README, cut down to its Cases table.</summary>
    private static string Readme(params string[] rows) =>
        $"## Cases\n| Case | Evidence | Verdict |\n| --- | --- | --- |\n{string.Join('\n', rows)}\n## Not measured\n";

    /// <summary>One row of a run's Cases table.</summary>
    private static string Case(string id, string verdict) => $"| {id} | `log.txt` | {verdict} |";

    /// <summary>Writes a file of the planted tree, making its folders.</summary>
    private void Write(string path, string text)
    {
        string file = Path.Combine(_base, path);
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        File.WriteAllText(file, text);
    }

    /// <summary>One entry of the gate, and where it stands. What can't be read plainly is null.</summary>
    private sealed record GateEntry(string At, string? Part, string? Allowance, IReadOnlyList<Proof>? Proofs);

    /// <summary>The run folder and the case an entry names as its proof.</summary>
    private sealed record Proof(string Folder, string CaseId);
}

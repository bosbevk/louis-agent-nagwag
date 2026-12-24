using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Nagwag.Rules.Tests.Categories;
using Nagwag.Rules.Tests.Layout;

namespace Nagwag.Rules.Tests.Hardware.Rigs;

/// <summary>
/// A bench rig over a real part runs only through the run's own bench case, which asks the gate first and always stops
/// the rig. So the name of a real rig stands nowhere that a test could build or run one another way.
/// </summary>
/// <remarks>
/// It finds the real rigs by what they are built on, never by a list, so the next part's rig is held as soon as it is
/// written. It reads names, never what they mean.
/// </remarks>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
public sealed class RealRigTests
{
    private const string Runner = "Nagwag.Devices.Drivers.IntegrationTests";
    private const string RunnerFolder = $"tests/{Runner}/";

    /// <summary>What every bench case shares, whose rigs are all pretend ones.</summary>
    private const string SharedFolder = $"{RunnerFolder}Bench/";

    // The runner's own names are text here, since no test project references another.
    private const string RigType = "IBenchRig";
    private const string RunsCase = "BenchCase.ForTheRun";
    private const string RunsCall = "RunAsync";

    /// <summary>How the name of a rig over pretend parts begins, when it stands beside the real one.</summary>
    private const string PretendStart = "Staged";

    /// <summary>The one test that may build a real rig itself, since it only stops it again.</summary>
    private const string BuildOnlyTest = "ARealRigThatWasOnlyBuilt_CanBeStopped";

    private const string Misplaced = "is a real rig, which only BenchCase.ForTheRun may build and run";
    private const string DoesMore = "does more than stop the real rig this test built";

    private const string PlantedFile = $"{RunnerFolder}Camera/Bench/PlantedTests.cs";
    private const string Fixture = "[TestFixture(typeof(BenchCameraRig))]";

    /// <summary>What a build-only test may call.</summary>
    private static readonly string[] StopsARig = ["StopAsync", "AssertItEndsAsync"];

    private string _base = "";

    /// <summary>Plants what a rig is, and one real rig with its pretend one beside it.</summary>
    [SetUp]
    public void MakeTheBase()
    {
        _base = TemporaryFolder.Make();
        Plant("Bench/Bounds/IBenchRig.cs", "public interface IBenchRig;");
        Plant("Bench/Fakes/PretendRig.cs",
            "public abstract class PretendRig : IBenchRig { public class PinsRig : PretendRig; }");
        Plant("Camera/Bench/BenchCameraRig.cs",
            "public class BenchCameraRig : IBenchRig, ICameraRig { static object Build() => new BenchCameraRig(); }");
        Plant("Camera/Bench/StagedCameraRig.cs", "public class StagedCameraRig() : BenchCameraRig(1);");
    }

    /// <summary>Takes the planted tree away.</summary>
    [TearDown]
    public void DeleteTheBase() => TemporaryFolder.Remove(_base);

    /// <summary>No test in the repository can build or run a real rig but through the run's bench case.</summary>
    [Test]
    public void EveryRealRig_RunsOnlyThroughTheRunsCase() => Assert.That(FindMisplaced(CSharpFiles.All), Is.Empty);

    /// <summary>The scan finds the rigs the repository has, and takes no pretend one for a real one.</summary>
    [Test]
    public void TheScan_FindsTheRealRigs()
    {
        var rigs = FindRealRigs(CSharpFiles.All);

        Assert.That(rigs,
            Is.SupersetOf(new[]
            {
                "BenchCameraRig", "BenchEmptyRoomRig", "BenchSomeoneThereRig", "BenchUnheardRadarRig"
            }));
        Assert.That(rigs.Intersect(["StagedCameraRig", "StagedPresenceRig", "PinsRig", "BenchPresenceRig"]), Is.Empty);
    }

    /// <summary>
    /// The scan reads the contract tests the real rigs run in and the tests that only build one, so it can't pass by
    /// knowing neither.
    /// </summary>
    [Test]
    public void TheScan_ReadsWhereTheRealRigsStand()
    {
        var files = CSharpFiles.All.Where(IsInRunner).ToList();
        var rigs = FindRealRigs(files);

        var fixtures = files.SelectMany(file => FindFixtures(file, rigs)).Select(type => type.Identifier.ValueText);
        var buildOnly = files.Where(file => FindBuildOnlyTests(file).Any()).Select(file => file.Path);

        Assert.That(fixtures,
            Is.SupersetOf(new[] { "BenchCameraContractTests", "BenchPresenceSensorContractTests" }));
        Assert.That(buildOnly,
            Is.SupersetOf(new[]
            {
                $"{RunnerFolder}Camera/Bench/BenchCameraRigTests.cs",
                $"{RunnerFolder}Presence/Bench/BenchPresenceRigTests.cs"
            }));
    }

    /// <summary>A real rig's name anywhere a rig could be built, kept or run by hand is named with its line.</summary>
    [TestCase("Task Runs() => _scene.RunAsync<BenchCameraRig>();")]
    [TestCase("Task Runs() => _scene.Case.RunAsync<BenchCameraRig>(Check);")]
    [TestCase("Task Runs() => BenchCase.ForTheRun.StartAsync<BenchCameraRig>(Check);")]
    [TestCase("object Rig => new BenchCameraRig();")]
    [TestCase("object Rig => new Camera.Bench.BenchCameraRig();")]
    [TestCase("object Rig => new global::BenchCameraRig();")]
    [TestCase("BenchCameraRig rig = new();")]
    [TestCase("BenchCameraRig? rig;")]
    [TestCase("bool Is(object rig) => rig is BenchCameraRig;")]
    [TestCase("void Runs<TRig>() where TRig : BenchCameraRig, new() { }")]
    [TestCase("class Rigs : List<BenchCameraRig>;")]
    [TestCase("[TestCase(TypeArgs = [typeof(BenchCameraRig)])] void Runs<TRig>() { }")]
    [TestCase("[TestCase(typeof(BenchCameraRig))] void Runs(Type rig) { }")]
    [TestCase("[TestFixture(TypeArgs = [typeof(BenchCameraRig)])] class Others<TRig>;")]
    [TestCase("TestCaseData Row => new() { TypeArgs = [typeof(BenchCameraRig)] };")]
    [TestCase("void Set(TestCaseData row) => row.TypeArgs = [typeof(BenchCameraRig)];")]
    [TestCase("string Name => Say(BenchCameraRig);")]
    public void ARealRigOutsideTheRunsCase_IsNamed(string member)
    {
        PlantTests(member);

        Assert.That(FindMisplaced(), Is.EqualTo(new[] { $"{PlantedFile}:6: BenchCameraRig {Misplaced}" }));
    }

    /// <summary>A using alias of a real rig is named, since it would let another name stand for it.</summary>
    [Test]
    public void AnAliasOfARealRig_IsNamed()
    {
        PlantTests("", above: "using Rig = Camera.Bench.BenchCameraRig;");

        Assert.That(FindMisplaced(), Is.EqualTo(new[] { $"{PlantedFile}:1: BenchCameraRig {Misplaced}" }));
    }

    /// <summary>
    /// In a class whose fixture is a real rig, the type parameter stands for that rig, so it is held the same way.
    /// </summary>
    [TestCase("object Rig => new TRig();", "TRig")]
    [TestCase("Task Runs() => _scene.RunAsync<TRig>();", "TRig")]
    [TestCase("TRig? rig;", "TRig")]
    [TestCase("Task Runs() => RunAsync<TOther>();", "TOther")]
    [TestCase("void Runs<T>() where T : TRig { }", "TRig")]
    public void ATypeParameterThatIsARealRig_IsNamedTheSame(string member, string name)
    {
        PlantTests(member, Fixture, "<TRig, TOther>");

        Assert.That(FindMisplaced(), Is.EqualTo(new[] { $"{PlantedFile}:6: {name} {Misplaced}" }));
    }

    /// <summary>The test that may build a real rig is named when it does anything with it but stop it.</summary>
    [TestCase("rig.QualifyAsync(token)", "QualifyAsync")]
    [TestCase("rig.Camera.CaptureAsync(token)", "CaptureAsync")]
    [TestCase("_scene.RunAsync<BenchCameraRig>()", "RunAsync")]
    public void ABuildOnlyTestThatDoesMore_IsNamed(string call, string name)
    {
        PlantTests($"async Task {BuildOnlyTest}() {{ var rig = new BenchCameraRig(); await {call}; }}");

        Assert.That(FindMisplaced(), Is.EqualTo(new[] { $"{PlantedFile}:6: {name} {DoesMore}" }));
    }

    /// <summary>
    /// A rig nobody listed is found: the next part's own, one nested in another type, and one that comes to a rig
    /// through an interface or a base of its own.
    /// </summary>
    [TestCase("public class BenchHeadRig : IBenchRig;")]
    [TestCase("public abstract class Scenes : IBenchRig { public sealed class BenchHeadRig() : Scenes(true); }")]
    [TestCase("public class BenchHeadRig : IHeadRig; public interface IHeadRig : Bounds.IBenchRig;")]
    [TestCase("record BenchHeadRig : Turned; abstract record Turned : Moved; abstract record Moved : IBenchRig;")]
    public void ARigNobodyListed_IsFoundAndHeld(string declared)
    {
        Plant("Motors/Bench/BenchHeadRig.cs", declared);
        PlantTests("object Rig => new BenchHeadRig();");

        Assert.That(FindRealRigs(CSharpFiles.In(_base)), Is.EquivalentTo(new[] { "BenchCameraRig", "BenchHeadRig" }));
        Assert.That(FindMisplaced(), Is.EqualTo(new[] { $"{PlantedFile}:6: BenchHeadRig {Misplaced}" }));
    }

    /// <summary>
    /// A real rig that shares its name with another type is held all the same, whichever of the two a test means.
    /// </summary>
    [Test]
    public void ARealRigThatSharesItsName_IsHeld()
    {
        Plant("Presence/Bench/PinsRig.cs", "public class PinsRig : IBenchRig;");
        PlantTests("object Rig => new PinsRig();");

        Assert.That(FindMisplaced(), Is.EqualTo(new[] { $"{PlantedFile}:6: PinsRig {Misplaced}" }));
    }

    /// <summary>A real rig's own file may name that rig as it likes, but no other real one.</summary>
    [Test]
    public void ARealRigThatBuildsAnother_IsNamed()
    {
        Plant("Presence/Bench/BenchDoorRig.cs", "public class BenchDoorRig : IBenchRig\n{\nBenchCameraRig _other;\n}");

        Assert.That(FindMisplaced(),
            Is.EqualTo(new[] { $"{RunnerFolder}Presence/Bench/BenchDoorRig.cs:6: BenchCameraRig {Misplaced}" }));
    }

    /// <summary>
    /// A real rig's name passes where nothing builds one, and where the run's case does. So does a pretend rig's
    /// anywhere, and a name in a comment or a string.
    /// </summary>
    [TestCase("Task Runs() => BenchCase.ForTheRun.RunAsync<BenchCameraRig>(Check);")]
    [TestCase("string Name => nameof(BenchCameraRig);")]
    [TestCase("void Holds() => Assert.That(Rigs, Is.EqualTo(new[] { typeof(BenchCameraRig) }));")]
    [TestCase("Type Rig => typeof(Camera.Bench.BenchCameraRig);")]
    [TestCase("BenchPart Part => BenchCameraRig.Part;")]
    [TestCase("class StagedOtherRig : BenchCameraRig;")]
    [TestCase("class StagedOtherRig() : Camera.Bench.BenchCameraRig(1);")]
    [TestCase("StagedCameraRig rig = new StagedCameraRig();")]
    [TestCase("Task Runs() => _scene.RunAsync<StagedCameraRig>();")]
    [TestCase("[TestCase(TypeArgs = [typeof(PretendRig.PinsRig)])] void Runs<TRig>() { TRig rig = new(); }")]
    [TestCase("// object Rig => new BenchCameraRig();")]
    [TestCase("/** <see cref=\"BenchCameraRig\" /> */ int _rig;")]
    [TestCase("string Said => \"new BenchCameraRig()\";")]
    public void ANameThatBuildsNoRealRig_Passes(string member)
    {
        PlantTests(member, above: "using static Camera.Bench.BenchCameraRig;");

        Assert.That(FindMisplaced(), Is.Empty);
    }

    /// <summary>A contract test over a real rig passes when its tests go through the run's case.</summary>
    [Test]
    public void AContractTestThroughTheRunsCase_Passes()
    {
        PlantTests("Task Holds(Check check) => BenchCase\n.ForTheRun.RunAsync<TRig>((rig, _) => check(rig));", Fixture,
            "<TRig> where TRig : class, IBenchRig, new()");

        Assert.That(FindMisplaced(), Is.Empty);
    }

    /// <summary>A test that builds a real rig and only stops it passes, on one rig or on several.</summary>
    [TestCase("", "()", "BenchCameraRig")]
    [TestCase("[TestCase(true, TypeArgs = [typeof(BenchCameraRig)])]", "<TRig>(bool isHeard)", "TRig")]
    public void ATestThatOnlyBuildsAndStopsARealRig_Passes(string attribute, string parameters, string rig)
    {
        PlantTests($$"""
                     {{attribute}} async Task {{BuildOnlyTest}}{{parameters}}
                     {
                         var rig = new {{rig}}();
                         await AssertItEndsAsync(rig.StopAsync(CancellationToken.None), "the rig stops");
                     }
                     """);

        Assert.That(FindMisplaced(), Is.Empty);
    }

    /// <summary>The names in the planted tree that stand where no real rig may.</summary>
    private List<string> FindMisplaced() => FindMisplaced(CSharpFiles.In(_base));

    /// <summary>Each name in the runner's project that stands where no real rig may, with its file and line.</summary>
    private static List<string> FindMisplaced(IReadOnlyList<CSharpFiles.CSharpFile> files)
    {
        var rigs = FindRealRigs(files);
        return
        [
            .. from file in files.Where(IsInRunner)
            from found in FindMisplaced(file, rigs)
                .Select(name => (Name: name, Defect: Misplaced))
                .Concat(FindCallsPastAStop(file).Select(name => (Name: name, Defect: DoesMore)))
            let line = CSharpFiles.CSharpFile.FindLine(found.Name.GetLocation())
            orderby file.Path, line
            select $"{file.Path}:{line}: {found.Name.Identifier.ValueText} {found.Defect}"
        ];
    }

    /// <summary>The names in this file that stand for a real rig where none may.</summary>
    private static IEnumerable<SimpleNameSyntax> FindMisplaced(CSharpFiles.CSharpFile file, HashSet<string> rigs)
    {
        // A rig may do as it likes with itself, so its own file is let off its name and no other.
        var named = rigs.Except(TypesIn(file).Select(NameOf)).ToHashSet();
        var written = NamesIn(file.Root).Where(name => named.Contains(name.Identifier.ValueText));

        var parameters =
            from fixture in FindFixtures(file, rigs)
            from parameter in fixture.TypeParameterList?.Parameters ?? []
            from name in NamesIn(fixture)
            where name.Identifier.ValueText == parameter.Identifier.ValueText
            select name;

        return written.Concat(parameters).Where(name => !IsInABuildOnlyTest(name) && !MayStand(name));
    }

    /// <summary>The calls in this file's build-only tests that do more than stop the rig.</summary>
    private static IEnumerable<SimpleNameSyntax> FindCallsPastAStop(CSharpFiles.CSharpFile file) =>
        from test in FindBuildOnlyTests(file)
        from name in NamesIn(test)
        let called = name.Identifier.ValueText
        where called.EndsWith("Async", StringComparison.Ordinal) && !StopsARig.Contains(called)
        select name;

    /// <summary>
    /// The names of the runner's rigs over a real part: every type outside the shared folder that can be built and
    /// comes to a rig through its bases, but for the pretend ones.
    /// </summary>
    private static HashSet<string> FindRealRigs(IReadOnlyList<CSharpFiles.CSharpFile> files)
    {
        var types = files.Where(IsInRunner)
            .SelectMany(file => TypesIn(file).Select(type => (file.Path, Type: type))).ToList();

        // Each round adds the types built on one already known to be a rig, until a round adds none.
        HashSet<string> known = [RigType];
        int before;
        do
        {
            before = known.Count;
            var added = types.Select(found => found.Type).Where(type => IsBuiltOn(type, known)).Select(NameOf);
            known.UnionWith([.. added]);
        } while (known.Count > before);

        return
        [
            .. types.Where(found => !found.Path.StartsWith(SharedFolder, StringComparison.Ordinal))
                .Select(found => found.Type)
                .Where(type => IsBuiltOn(type, known) && CanBeBuilt(type))
                .Select(NameOf)
                .Where(name => !name.StartsWith(PretendStart, StringComparison.Ordinal))
        ];
    }

    /// <summary>The classes in this file whose fixture is a real rig.</summary>
    private static IEnumerable<TypeDeclarationSyntax> FindFixtures(CSharpFiles.CSharpFile file, HashSet<string> rigs) =>
        TypesIn(file).Where(type => type.AttributeLists
            .SelectMany(list => list.Attributes)
            .Where(IsFixture)
            .SelectMany(attribute => attribute.ArgumentList?.Arguments ?? [])
            .Select(argument => argument.Expression)
            .OfType<TypeOfExpressionSyntax>()
            .Any(given => rigs.Contains(AttributeSections.SimpleNameOf(given.Type))));

    /// <summary>The tests in this file that may build a real rig, as long as they only stop it.</summary>
    private static IEnumerable<MethodDeclarationSyntax> FindBuildOnlyTests(CSharpFiles.CSharpFile file) =>
        file.Root.DescendantNodes().OfType<MethodDeclarationSyntax>().Where(IsBuildOnly);

    /// <summary>Whether a real rig's name may stand here: nothing builds one there, or the run's case does.</summary>
    private static bool MayStand(SimpleNameSyntax name) => FindWholeName(name).Parent switch
    {
        // A type built on a rig is held by its own name, and a type parameter opens its own constraints.
        BaseTypeSyntax or TypeParameterConstraintClauseSyntax => true,
        UsingDirectiveSyntax opened => opened.StaticKeyword.IsKind(SyntaxKind.StaticKeyword),

        // What follows the dot is the rig type's own member.
        QualifiedNameSyntax or MemberAccessExpressionSyntax => true,
        TypeOfExpressionSyntax type => IsOnlyLookedAt(type),
        ArgumentSyntax { Parent.Parent: InvocationExpressionSyntax call } => call.Expression.ToString() == "nameof",
        TypeArgumentListSyntax { Parent: GenericNameSyntax call } => IsTheRunsCase(call),
        _ => false
    };

    /// <summary>
    /// Whether no test is handed this type to build. In code that is all but a <c>TypeArgs</c>, and in an attribute
    /// only a fixture's argument, since its class is held.
    /// </summary>
    private static bool IsOnlyLookedAt(TypeOfExpressionSyntax type) =>
        type.FirstAncestorOrSelf<AttributeSyntax>() is { } attribute
            ? IsFixture(attribute) && type.Parent is AttributeArgumentSyntax { NameEquals: null }
            : !type.Ancestors().OfType<AssignmentExpressionSyntax>()
                .Any(set => AttributeSections.SimpleNameOf(set.Left) == "TypeArgs");

    /// <summary>Whether this call is the run's bench case running a rig.</summary>
    private static bool IsTheRunsCase(GenericNameSyntax call) =>
        call.Identifier.ValueText == RunsCall &&
        call.Parent is MemberAccessExpressionSyntax access &&
        access.Expression.WithoutTrivia().NormalizeWhitespace().ToString() == RunsCase;

    /// <summary>The name with every namespace and type written before it.</summary>
    private static SyntaxNode FindWholeName(SimpleNameSyntax name)
    {
        SyntaxNode whole = name;
        while (whole.Parent is QualifiedNameSyntax or AliasQualifiedNameSyntax or MemberAccessExpressionSyntax &&
               whole.Parent.ChildNodes().Last() == whole)
            whole = whole.Parent;

        return whole;
    }

    /// <summary>Whether the type names one of these among its bases.</summary>
    private static bool IsBuiltOn(TypeDeclarationSyntax type, HashSet<string> bases) =>
        type.BaseList?.Types.Any(given => bases.Contains(AttributeSections.SimpleNameOf(given.Type))) ?? false;

    /// <summary>Whether somebody can build one, which an interface or an abstract class doesn't allow.</summary>
    private static bool CanBeBuilt(TypeDeclarationSyntax type) =>
        type is not InterfaceDeclarationSyntax && !type.Modifiers.Any(SyntaxKind.AbstractKeyword);

    /// <summary>Whether the attribute makes a class a fixture.</summary>
    private static bool IsFixture(AttributeSyntax attribute) => AttributeSections.NameOf(attribute) == "TestFixture";

    /// <summary>Whether this is the test that may build a real rig.</summary>
    private static bool IsBuildOnly(MethodDeclarationSyntax method) => method.Identifier.ValueText == BuildOnlyTest;

    /// <summary>Whether this stands in such a test, or in an attribute above it.</summary>
    private static bool IsInABuildOnlyTest(SyntaxNode node) =>
        node.Ancestors().OfType<MethodDeclarationSyntax>().Any(IsBuildOnly);

    /// <summary>The name a type is declared by.</summary>
    private static string NameOf(TypeDeclarationSyntax type) => type.Identifier.ValueText;

    /// <summary>Every type the file declares, nested ones too.</summary>
    private static IEnumerable<TypeDeclarationSyntax> TypesIn(CSharpFiles.CSharpFile file) =>
        file.Root.DescendantNodes().OfType<TypeDeclarationSyntax>();

    /// <summary>Every name the code below this node uses, which leaves out comments and strings.</summary>
    private static IEnumerable<SimpleNameSyntax> NamesIn(SyntaxNode node) =>
        node.DescendantNodes().OfType<SimpleNameSyntax>();

    /// <summary>Whether the file is one of the bench runner's.</summary>
    private static bool IsInRunner(CSharpFiles.CSharpFile file) =>
        file.Path.StartsWith(RunnerFolder, StringComparison.Ordinal);

    /// <summary>Plants a class of tests with one member, on line 6, and this attribute above the class.</summary>
    private void PlantTests(string member, string attribute = "", string parameters = "", string above = "") =>
        Plant("Camera/Bench/PlantedTests.cs", $"class PlantedTests{parameters}\n{{\n{member}\n}}", $"{above}\n",
            attribute);

    /// <summary>Writes a file of the planted runner, with its type on line 4.</summary>
    private void Plant(string path, string type, string above = "\n", string attribute = "")
    {
        string file = Path.Combine(_base, RunnerFolder, path);
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        File.WriteAllText(file, $"{above}namespace {Runner};\n{attribute}\n{type}\n");
    }
}

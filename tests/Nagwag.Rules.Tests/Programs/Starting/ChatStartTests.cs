using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Nagwag.Rules.Tests.Layout;

namespace Nagwag.Rules.Tests.Programs.Starting;

/// <summary>
/// A test starts the bench's command line through <c>BenchProgram</c>, which gives it a photo folder of its own and
/// refuses a start without it. One that did either itself could forget that, and write to the person's kept events.
/// </summary>
public sealed class ChatStartTests
{
    private const string TheOnePlace = "tests/Nagwag.Bench.Testing/BenchProgram.cs";

    /// <summary>The types a file that has to do with the program names.</summary>
    private static readonly string[] OfTheProgram = ["BenchProgram", "ChatProgram", "PersonsSettings"];

    private string _base = "";

    /// <summary>A temporary folder for a planted tree, taken away after each test.</summary>
    [SetUp]
    public void MakeTheBase() => _base = TemporaryFolder.Make();

    /// <summary>Takes the planted tree away, when a test made one.</summary>
    [TearDown]
    public void DeleteTheBase() => TemporaryFolder.Remove(_base);

    /// <summary>No test makes such a start itself, or runs one that nobody looked at.</summary>
    [Test]
    public void EveryStart_IsMadeAndRunInOnePlace() => Assert.That(FindOwnStarts(CSharpFiles.All), Is.Empty);

    /// <summary>A file that does is named with its line, and the one place that may isn't.</summary>
    [TestCase("new ProcessStartInfo(\"dotnet\", [BenchProgram.Assembly])", true)]
    [TestCase("Process.Start(ChatProgram.Prepare())", true)]
    [TestCase("new Process { StartInfo = ChatProgram.Prepare() }", true)]
    [TestCase("Look(new Process { StartInfo = ChatProgram.Prepare() }, RefuseStrayPhotos)", false)]
    [TestCase("BenchProgram.Start(ChatProgram.Prepare())", false)]
    [TestCase("Process.Start(\"ssh\")", false)]
    public void AStartOfItsOwn_IsNamed(string made, bool isNamed)
    {
        foreach (var path in (string[])["tests/A/X.cs", TheOnePlace])
        {
            var full = Path.Combine(_base, path);
            Directory.CreateDirectory(Path.GetDirectoryName(full)!);
            File.WriteAllText(full, $"class X\n{{\n    object s = {made};\n}}");
        }

        Assert.That(FindOwnStarts(CSharpFiles.In(_base)), Is.EqualTo(isNamed ? new[] { "tests/A/X.cs:3" } : []));
    }

    private static List<string> FindOwnStarts(IEnumerable<CSharpFiles.CSharpFile> files) =>
    [
        .. from file in files
        where file.Path != TheOnePlace
        let nodes = file.Root.DescendantNodes().ToList()
        let names = nodes.OfType<IdentifierNameSyntax>().Select(name => name.Identifier.Text).ToHashSet()
        where OfTheProgram.Any(names.Contains)
        from node in nodes
        where IsOwnStart(node, isLookedAt: names.Contains("RefuseStrayPhotos"))
        select $"{file.Path}:{CSharpFiles.CSharpFile.FindLine(node.GetLocation())}"
    ];

    /// <summary>Whether this makes a start, or runs one without having it looked at.</summary>
    private static bool IsOwnStart(SyntaxNode node, bool isLookedAt) => node switch
    {
        ObjectCreationExpressionSyntax made when made.Type.ToString() == "ProcessStartInfo" =>
            made.ArgumentList?.ToString().Contains("BenchProgram") == true,
        ObjectCreationExpressionSyntax made => made.Type.ToString() == "Process" && !isLookedAt,
        InvocationExpressionSyntax call => call.Expression.ToString() == "Process.Start",
        _ => false
    };
}

using Microsoft.CodeAnalysis.CSharp.Syntax;
using Nagwag.Rules.Tests.Layout;

namespace Nagwag.Rules.Tests.Programs.Starting;

/// <summary>
/// A test starts the bench's command line through <c>BenchProgram.PrepareStart</c>, which gives it a photo folder of
/// its own. One that made the start itself could forget that, and write to the person's kept events.
/// </summary>
public sealed class ChatStartTests
{
    private const string TheOnePlace = "tests/Nagwag.Bench.Testing/BenchProgram.cs";

    private string _base = "";

    /// <summary>A temporary folder for a planted tree, taken away after each test.</summary>
    [SetUp]
    public void MakeTheBase() => _base = TemporaryFolder.Make();

    /// <summary>Takes the planted tree away, when a test made one.</summary>
    [TearDown]
    public void DeleteTheBase() => TemporaryFolder.Remove(_base);

    /// <summary>No test makes such a start itself.</summary>
    [Test]
    public void EveryStart_IsMadeInOnePlace() => Assert.That(FindOwnStarts(CSharpFiles.All), Is.Empty);

    /// <summary>A file that makes one is named with its line, and the one place that may isn't.</summary>
    [Test]
    public void AStartOfItsOwn_IsNamed()
    {
        const string code = "class X\n{\n    object s = new ProcessStartInfo(\"dotnet\", [BenchProgram.Assembly]);\n}";
        foreach (var path in (string[])["tests/A/X.cs", TheOnePlace])
        {
            var full = Path.Combine(_base, path);
            Directory.CreateDirectory(Path.GetDirectoryName(full)!);
            File.WriteAllText(full, code);
        }

        Assert.That(FindOwnStarts(CSharpFiles.In(_base)), Is.EqualTo(new[] { "tests/A/X.cs:3" }));
    }

    private static List<string> FindOwnStarts(IEnumerable<CSharpFiles.CSharpFile> files) =>
    [
        .. from file in files
        where file.Path != TheOnePlace
        let nodes = file.Root.DescendantNodes().ToList()
        where nodes.OfType<IdentifierNameSyntax>().Any(name => name.Identifier.Text == "BenchProgram")
        from made in nodes.OfType<ObjectCreationExpressionSyntax>()
        where made.Type.ToString() == "ProcessStartInfo"
        select $"{file.Path}:{CSharpFiles.CSharpFile.FindLine(made.GetLocation())}"
    ];
}

using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Nagwag.Rules.Tests.Layout;

/// <summary>
/// Keeps every C# file in src/ and tests/ in the namespace its folder spells: src/Nagwag.A/B/X.cs is in
/// Nagwag.A.B. A program of top-level statements has none.
/// </summary>
public sealed class NamespaceFolderTests
{
    private string _base = "";

    /// <summary>A temporary folder for a planted tree, taken away after each test.</summary>
    [SetUp]
    public void MakeTheBase() => _base = TemporaryFolder.Make();

    /// <summary>Takes the planted tree away, when a test made one.</summary>
    [TearDown]
    public void DeleteTheBase() => TemporaryFolder.Remove(_base);

    /// <summary>Every file of the repository is in its folder's namespace.</summary>
    [Test]
    public void EveryFile_IsInItsFoldersNamespace() => Assert.That(FindProblems(CSharpFiles.All), Is.Empty);

    /// <summary>The walk reads many files, so it can't pass by reading nothing.</summary>
    [Test]
    public void TheWalk_ReadsManyFiles() => Assert.That(CSharpFiles.All.Count, Is.GreaterThan(500));

    /// <summary>A file in another namespace is named with the one it should have.</summary>
    [Test]
    public void AWrongNamespace_IsNamedWithTheRightOne()
    {
        Plant("src/Nagwag.A/B/X.cs", "namespace Nagwag.A.C;\n\npublic class X { }");
        Plant("src/Nagwag.A/B/Y.cs", "namespace Nagwag.A.B;\n\npublic class Y { }");

        Assert.That(FindProblems(CSharpFiles.In(_base)),
            Is.EqualTo(new[] { "src/Nagwag.A/B/X.cs: namespace Nagwag.A.C, should be Nagwag.A.B" }));
    }

    /// <summary>A program of top-level statements may have no namespace, and its types may sit beside them.</summary>
    [Test]
    public void ATopLevelProgram_NeedsNoNamespace()
    {
        Plant("src/Nagwag.A/Program.cs", "System.Console.WriteLine(1);\n\nclass Helper { }");

        Assert.That(FindProblems(CSharpFiles.In(_base)), Is.Empty);
    }

    /// <summary>A type with no namespace and no top-level statements is named.</summary>
    [Test]
    public void ATypeOutsideAnyNamespace_IsNamed()
    {
        Plant("src/Nagwag.A/X.cs", "public class X { }");

        Assert.That(FindProblems(CSharpFiles.In(_base)),
            Is.EqualTo(new[] { "src/Nagwag.A/X.cs: a type outside any namespace, should be in Nagwag.A" }));
    }

    /// <summary>A second block namespace beside the right one is named.</summary>
    [Test]
    public void ASecondNamespace_IsNamed()
    {
        Plant("src/Nagwag.A/X.cs", "namespace Nagwag.A { class X { } }\nnamespace Other { class Y { } }");

        Assert.That(FindProblems(CSharpFiles.In(_base)),
            Is.EqualTo(new[] { "src/Nagwag.A/X.cs: namespace Other, should be Nagwag.A" }));
    }

    /// <summary>A namespace nested inside the right one, whose full name differs, is named.</summary>
    [Test]
    public void ANamespaceNestedInTheRightOne_IsNamedWithItsFullName()
    {
        Plant("src/Nagwag.A/X.cs", "namespace Nagwag.A { class X { } namespace B { class Y { } } }");

        Assert.That(FindProblems(CSharpFiles.In(_base)),
            Is.EqualTo(new[] { "src/Nagwag.A/X.cs: namespace Nagwag.A.B, should be Nagwag.A" }));
    }

    /// <summary>Writes a C# file into the planted tree.</summary>
    private void Plant(string path, string code)
    {
        string full = Path.Combine(_base, path);
        Directory.CreateDirectory(Path.GetDirectoryName(full)!);
        File.WriteAllText(full, code);
    }

    /// <summary>One line for each file whose namespace isn't its folder's.</summary>
    private static List<string> FindProblems(IEnumerable<CSharpFiles.CSharpFile> files) =>
        files.SelectMany(FindProblems).ToList();

    /// <summary>The lines for one file: a namespace that isn't its folder's, or a type outside any namespace.</summary>
    private static IEnumerable<string> FindProblems(CSharpFiles.CSharpFile file)
    {
        string expected = FindExpectedNamespace(file.Path);
        var unit = (CompilationUnitSyntax)file.Root;

        bool hasStatements = unit.Members.Any(member => member is GlobalStatementSyntax);
        bool hasLooseType =
            unit.Members.Any(member => member is BaseTypeDeclarationSyntax or DelegateDeclarationSyntax);
        if (hasLooseType && !hasStatements)
            yield return $"{file.Path}: a type outside any namespace, should be in {expected}";

        foreach (var declared in unit.DescendantNodes().OfType<BaseNamespaceDeclarationSyntax>())
        {
            string name = ReadFullName(declared);
            if (name != expected) yield return $"{file.Path}: namespace {name}, should be {expected}";
        }
    }

    /// <summary>The namespace a file's folder spells: the project's folder, then each folder below it.</summary>
    private static string FindExpectedNamespace(string path) =>
        string.Join('.', path.Split('/').Skip(1).SkipLast(1));

    /// <summary>A namespace's name with every block namespace around it written in front.</summary>
    internal static string ReadFullName(BaseNamespaceDeclarationSyntax declared) =>
        string.Join('.', declared.AncestorsAndSelf().OfType<BaseNamespaceDeclarationSyntax>().Reverse()
            .Select(each => each.Name.ToString()));
}

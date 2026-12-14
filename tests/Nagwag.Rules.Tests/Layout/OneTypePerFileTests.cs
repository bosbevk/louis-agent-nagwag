using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Nagwag.Rules.Tests.Layout;

/// <summary>
/// Keeps every C# file in src/ and tests/ to one top-level type. A nested type is part of its outer one.
/// </summary>
public sealed class OneTypePerFileTests
{
    private string _base = "";

    /// <summary>A temporary folder for a planted tree, taken away after each test.</summary>
    [SetUp]
    public void MakeTheBase() => _base = TemporaryFolder.Make();

    /// <summary>Takes the planted tree away, when a test made one.</summary>
    [TearDown]
    public void DeleteTheBase() => TemporaryFolder.Remove(_base);

    /// <summary>Every file of the repository holds one top-level type at most.</summary>
    [Test]
    public void EveryFile_HoldsOneTopLevelType() => Assert.That(Problems(CSharpFiles.All), Is.Empty);

    /// <summary>Two classes in a file are both named.</summary>
    [Test]
    public void TwoClasses_AreNamed()
    {
        Plant("src/Nagwag.A/X.cs", "namespace Nagwag.A;\n\npublic class X { }\n\npublic class Y { }");

        Assert.That(Problems(CSharpFiles.In(_base)),
            Is.EqualTo(new[] { "src/Nagwag.A/X.cs: 2 top-level types: X, Y" }));
    }

    /// <summary>A file-scoped type counts like any other.</summary>
    [Test]
    public void AFileScopedType_Counts()
    {
        Plant("src/Nagwag.A/X.cs", "namespace Nagwag.A;\n\npublic class X { }\n\nfile class Y { }");

        Assert.That(Problems(CSharpFiles.In(_base)),
            Is.EqualTo(new[] { "src/Nagwag.A/X.cs: 2 top-level types: X, Y" }));
    }

    /// <summary>An enum and a delegate beside a class all count.</summary>
    [Test]
    public void AnEnumAndADelegateBesideAClass_AreNamed()
    {
        Plant("src/Nagwag.A/X.cs",
            "namespace Nagwag.A;\n\npublic class X { }\n\npublic enum Kind { A }\n\npublic delegate void Done();");

        Assert.That(Problems(CSharpFiles.In(_base)),
            Is.EqualTo(new[] { "src/Nagwag.A/X.cs: 3 top-level types: X, Kind, Done" }));
    }

    /// <summary>Types in a block namespace count too.</summary>
    [Test]
    public void TwoTypesInABlockNamespace_AreNamed()
    {
        Plant("src/Nagwag.A/X.cs", "namespace Nagwag.A { struct X { } interface Y { } record Z; }");

        Assert.That(Problems(CSharpFiles.In(_base)),
            Is.EqualTo(new[] { "src/Nagwag.A/X.cs: 3 top-level types: X, Y, Z" }));
    }

    /// <summary>A nested type is part of its outer one.</summary>
    [Test]
    public void ANestedClass_Passes()
    {
        Plant("src/Nagwag.A/X.cs", "namespace Nagwag.A;\n\npublic class X { public class Inner { } enum E { A } }");

        Assert.That(Problems(CSharpFiles.In(_base)), Is.Empty);
    }

    /// <summary>One type is how it should be.</summary>
    [Test]
    public void OneType_Passes()
    {
        Plant("src/Nagwag.A/X.cs", "namespace Nagwag.A;\n\npublic class X { }");

        Assert.That(Problems(CSharpFiles.In(_base)), Is.Empty);
    }

    /// <summary>Writes a C# file into the planted tree.</summary>
    private void Plant(string path, string code)
    {
        string full = Path.Combine(_base, path);
        Directory.CreateDirectory(Path.GetDirectoryName(full)!);
        File.WriteAllText(full, code);
    }

    /// <summary>One line for each file that holds more than one top-level type.</summary>
    private static List<string> Problems(IEnumerable<CSharpFiles.CSharpFile> files) =>
        files.Select(file => (file.Path, Names: TopLevelTypeNames(file.Root)))
            .Where(found => found.Names.Count > 1)
            .Select(found => $"{found.Path}: {found.Names.Count} top-level types: {string.Join(", ", found.Names)}")
            .ToList();

    /// <summary>The names of the types declared in the file or in a namespace, never a nested one.</summary>
    private static List<string> TopLevelTypeNames(SyntaxNode node) =>
        node.ChildNodes().SelectMany<SyntaxNode, string>(child => child switch
        {
            BaseTypeDeclarationSyntax type => [type.Identifier.Text],
            DelegateDeclarationSyntax declared => [declared.Identifier.Text],
            BaseNamespaceDeclarationSyntax space => TopLevelTypeNames(space),
            _ => Array.Empty<string>()
        }).ToList();
}

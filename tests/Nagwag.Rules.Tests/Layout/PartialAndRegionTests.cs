using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Nagwag.Rules.Tests.Layout;

/// <summary>
/// Keeps `partial` for what needs it, a library import, a generated regex or a page's code-behind, and keeps every
/// `#region` out, since neither may hide a file's size.
/// </summary>
public sealed class PartialAndRegionTests
{
    private static readonly string[] GeneratorAttributes = ["LibraryImport", "GeneratedRegex"];

    private static readonly string[] CodeBehindEndings = [".razor.cs", ".xaml.cs"];

    private string _base = "";

    /// <summary>A temporary folder for a planted tree, taken away after each test.</summary>
    [SetUp]
    public void MakeTheBase() => _base = TemporaryFolder.Make();

    /// <summary>Takes the planted tree away, when a test made one.</summary>
    [TearDown]
    public void DeleteTheBase() => TemporaryFolder.Remove(_base);

    /// <summary>Every file of the repository keeps to both rules.</summary>
    [Test]
    public void EveryFile_KeepsPartialAndRegionInCheck() => Assert.That(Problems(CSharpFiles.All), Is.Empty);

    /// <summary>A partial class that holds no generated member is named with its line.</summary>
    [Test]
    public void APartialClassWithNoGenerator_IsNamed()
    {
        Plant("src/Nagwag.A/X.cs", "namespace Nagwag.A;\n\npublic partial class X { }");

        Assert.That(Problems(CSharpFiles.In(_base)),
            Is.EqualTo(new[] { "src/Nagwag.A/X.cs:3: partial type X holds no [LibraryImport] or [GeneratedRegex]" }));
    }

    /// <summary>A region is named with its line.</summary>
    [Test]
    public void ARegion_IsNamed()
    {
        Plant("src/Nagwag.A/X.cs", "namespace Nagwag.A;\n\npublic class X\n{\n#region Stuff\n#endregion\n}");

        Assert.That(Problems(CSharpFiles.In(_base)),
            Is.EqualTo(new[] { "src/Nagwag.A/X.cs:5: #region", "src/Nagwag.A/X.cs:6: #endregion" }));
    }

    /// <summary>A partial type with a library import in it is allowed.</summary>
    [Test]
    public void APartialWithALibraryImport_Passes()
    {
        Plant("src/Nagwag.A/X.cs",
            "namespace Nagwag.A;\n\npublic static partial class X\n{\n"
            + "    [LibraryImport(\"c\")]\n    private static partial int Open();\n}");

        Assert.That(Problems(CSharpFiles.In(_base)), Is.Empty);
    }

    /// <summary>A partial type with a generated regex in it is allowed, spelled with or without Attribute.</summary>
    [Test]
    public void APartialWithAGeneratedRegex_Passes()
    {
        Plant("src/Nagwag.A/X.cs",
            "namespace Nagwag.A;\n\npublic partial class X\n{\n"
            + "    [GeneratedRegexAttribute(\"a\")]\n    private static partial Regex Find();\n}");

        Assert.That(Problems(CSharpFiles.In(_base)), Is.Empty);
    }

    /// <summary>An outer type is partial because a nested type's library import needs it, so it isn't named.</summary>
    [Test]
    public void AnOuterPartialOfANestedLibraryImport_Passes()
    {
        Plant("src/Nagwag.A/X.cs",
            "namespace Nagwag.A;\n\npublic static partial class X\n{\n    private static partial class Native\n    {\n"
            + "        [LibraryImport(\"c\")]\n        private static partial int Open();\n    }\n}");

        Assert.That(Problems(CSharpFiles.In(_base)), Is.Empty);
    }

    /// <summary>A page's code-behind may be partial.</summary>
    [Test]
    public void ACodeBehind_Passes()
    {
        Plant("src/Nagwag.A/Foo.razor.cs", "namespace Nagwag.A;\n\npublic partial class Foo { }");

        Assert.That(Problems(CSharpFiles.In(_base)), Is.Empty);
    }

    /// <summary>Writes a C# file into the planted tree.</summary>
    private void Plant(string path, string code)
    {
        string full = Path.Combine(_base, path);
        Directory.CreateDirectory(Path.GetDirectoryName(full)!);
        File.WriteAllText(full, code);
    }

    /// <summary>One line for each partial type with no reason to be, and each region directive.</summary>
    private static List<string> Problems(IEnumerable<CSharpFiles.CSharpFile> files) =>
        files.SelectMany(file => PartialProblems(file).Concat(RegionProblems(file))).ToList();

    /// <summary>The partial types of a file that are neither a code-behind nor hold a generated member.</summary>
    private static IEnumerable<string> PartialProblems(CSharpFiles.CSharpFile file)
    {
        if (CodeBehindEndings.Any(ending => file.Path.EndsWith(ending, StringComparison.Ordinal))) yield break;

        var partials = file.Root.DescendantNodes().OfType<TypeDeclarationSyntax>()
            .Where(type => type.Modifiers.Any(SyntaxKind.PartialKeyword));
        foreach (var type in partials.Where(type => !HoldsGeneratedMember(type)))
            yield return $"{file.Path}:{LineOf(type.Identifier.GetLocation())}: partial type {type.Identifier.Text} "
                         + "holds no [LibraryImport] or [GeneratedRegex]";
    }

    /// <summary>
    /// Whether a member of this declaration, or of a type nested in it, carries a library import or a generated
    /// regex: the generator needs every type around the member partial.
    /// </summary>
    private static bool HoldsGeneratedMember(TypeDeclarationSyntax type) =>
        type.DescendantNodes().OfType<MemberDeclarationSyntax>().SelectMany(member => member.AttributeLists)
            .SelectMany(list => list.Attributes)
            .Any(attribute => GeneratorAttributes.Contains(ShortName(attribute)));

    /// <summary>An attribute's own name, with any namespace and any Attribute ending taken off.</summary>
    private static string ShortName(AttributeSyntax attribute)
    {
        string name = attribute.Name.ToString().Split('.').Last();
        return name.EndsWith("Attribute", StringComparison.Ordinal) ? name[..^"Attribute".Length] : name;
    }

    /// <summary>One line for each region or endregion directive in a file.</summary>
    private static IEnumerable<string> RegionProblems(CSharpFiles.CSharpFile file) =>
        file.Root.DescendantTrivia(descendIntoTrivia: true)
            .Where(trivia => trivia.IsKind(SyntaxKind.RegionDirectiveTrivia)
                             || trivia.IsKind(SyntaxKind.EndRegionDirectiveTrivia))
            .Select(trivia => $"{file.Path}:{LineOf(trivia.GetLocation())}: "
                              + (trivia.IsKind(SyntaxKind.RegionDirectiveTrivia) ? "#region" : "#endregion"));

    /// <summary>The line a location starts on, counted from one.</summary>
    private static int LineOf(Location location) => location.GetLineSpan().StartLinePosition.Line + 1;
}

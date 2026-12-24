using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Nagwag.Rules.Tests.Layout;

/// <summary>
/// Keeps `partial` for what needs it, a library import, a generated regex or a page's code-behind, and keeps every
/// `#region` out, since neither may hide a file's size. It keeps every `#if` out too, since one hides code from the
/// rule tests.
/// </summary>
public sealed class HiddenCodeTests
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

    /// <summary>Every file of the repository keeps to all three rules.</summary>
    [Test]
    public void EveryFile_HidesNoCode() => Assert.That(FindProblems(CSharpFiles.All), Is.Empty);

    /// <summary>A partial class that holds no generated member is named with its line.</summary>
    [Test]
    public void APartialClassWithNoGenerator_IsNamed()
    {
        Plant("src/Nagwag.A/X.cs", "namespace Nagwag.A;\n\npublic partial class X { }");

        Assert.That(FindProblems(CSharpFiles.In(_base)),
            Is.EqualTo(new[] { "src/Nagwag.A/X.cs:3: partial type X holds no [LibraryImport] or [GeneratedRegex]" }));
    }

    /// <summary>A region is named with its line.</summary>
    [Test]
    public void ARegion_IsNamed()
    {
        Plant("src/Nagwag.A/X.cs", "namespace Nagwag.A;\n\npublic class X\n{\n#region Stuff\n#endregion\n}");

        Assert.That(FindProblems(CSharpFiles.In(_base)),
            Is.EqualTo(new[] { "src/Nagwag.A/X.cs:5: #region", "src/Nagwag.A/X.cs:6: #endregion" }));
    }

    /// <summary>
    /// An #if is named with its line, in src/ and in tests/. NET is a symbol every build has, so what it guards is
    /// built, and no test that reads through <see cref="CSharpFiles"/> would see it.
    /// </summary>
    [TestCase("src/Nagwag.A/X.cs")]
    [TestCase("tests/Nagwag.Devices.Drivers.IntegrationTests/Bench/X.cs")]
    public void AnIf_IsNamed(string file)
    {
        Plant(file, "#if NET\nusing Nagwag.Devices.Drivers.Presence;\n#endif\n\nnamespace Planted;\n\nclass X { }");

        Assert.That(FindProblems(CSharpFiles.In(_base)), Is.EqualTo(new[] { $"{file}:1: #if" }));
    }

    /// <summary>The same words in a comment or a string are no directive, not even at the start of a line.</summary>
    [Test]
    public void AnIfInACommentOrAString_Passes()
    {
        Plant("src/Nagwag.A/X.cs",
            "namespace Nagwag.A;\n\n// #if NET\n/*\n#if NET\n*/\nclass X\n{\n    string s = @\"\n#if NET\n\";\n}");

        Assert.That(FindProblems(CSharpFiles.In(_base)), Is.Empty);
    }

    /// <summary>A partial type with a library import in it is allowed.</summary>
    [Test]
    public void APartialWithALibraryImport_Passes()
    {
        Plant("src/Nagwag.A/X.cs",
            """
            namespace Nagwag.A;

            public static partial class X
            {
                [LibraryImport("c")]
                private static partial int Open();
            }
            """);

        Assert.That(FindProblems(CSharpFiles.In(_base)), Is.Empty);
    }

    /// <summary>A partial type with a generated regex in it is allowed, spelled with or without Attribute.</summary>
    [Test]
    public void APartialWithAGeneratedRegex_Passes()
    {
        Plant("src/Nagwag.A/X.cs",
            """
            namespace Nagwag.A;

            public partial class X
            {
                [GeneratedRegexAttribute("a")]
                private static partial Regex Find();
            }
            """);

        Assert.That(FindProblems(CSharpFiles.In(_base)), Is.Empty);
    }

    /// <summary>An outer type is partial because a nested type's library import needs it, so it isn't named.</summary>
    [Test]
    public void AnOuterPartialOfANestedLibraryImport_Passes()
    {
        Plant("src/Nagwag.A/X.cs",
            """
            namespace Nagwag.A;

            public static partial class X
            {
                private static partial class Native
                {
                    [LibraryImport("c")]
                    private static partial int Open();
                }
            }
            """);

        Assert.That(FindProblems(CSharpFiles.In(_base)), Is.Empty);
    }

    /// <summary>A page's code-behind may be partial.</summary>
    [Test]
    public void ACodeBehind_Passes()
    {
        Plant("src/Nagwag.A/Foo.razor.cs", "namespace Nagwag.A;\n\npublic partial class Foo { }");

        Assert.That(FindProblems(CSharpFiles.In(_base)), Is.Empty);
    }

    /// <summary>Writes a C# file into the planted tree.</summary>
    private void Plant(string path, string code)
    {
        string full = Path.Combine(_base, path);
        Directory.CreateDirectory(Path.GetDirectoryName(full)!);
        File.WriteAllText(full, code);
    }

    /// <summary>One line for each partial type with no reason to be, and each directive that hides code.</summary>
    private static List<string> FindProblems(IEnumerable<CSharpFiles.CSharpFile> files) =>
        files.SelectMany(file => FindPartialProblems(file).Concat(FindDirectiveProblems(file))).ToList();

    /// <summary>The partial types of a file that are neither a code-behind nor hold a generated member.</summary>
    private static IEnumerable<string> FindPartialProblems(CSharpFiles.CSharpFile file)
    {
        if (CodeBehindEndings.Any(ending => file.Path.EndsWith(ending, StringComparison.Ordinal))) yield break;

        var partials = file.Root.DescendantNodes().OfType<TypeDeclarationSyntax>()
            .Where(type => type.Modifiers.Any(SyntaxKind.PartialKeyword));
        foreach (var type in partials.Where(type => !HoldsGeneratedMember(type)))
        {
            int line = CSharpFiles.CSharpFile.FindLine(type.Identifier.GetLocation());
            string name = type.Identifier.Text;
            yield return $"{file.Path}:{line}: partial type {name} holds no [LibraryImport] or [GeneratedRegex]";
        }
    }

    /// <summary>
    /// Whether a member of this declaration, or of a type nested in it, carries a library import or a generated
    /// regex: the generator needs every type around the member partial.
    /// </summary>
    private static bool HoldsGeneratedMember(TypeDeclarationSyntax type) =>
        type.DescendantNodes().OfType<MemberDeclarationSyntax>().SelectMany(member => member.AttributeLists)
            .SelectMany(list => list.Attributes)
            .Any(attribute => GeneratorAttributes.Contains(ReadShortName(attribute)));

    /// <summary>An attribute's own name, with any namespace and any Attribute ending taken off.</summary>
    private static string ReadShortName(AttributeSyntax attribute)
    {
        string name = attribute.Name.ToString().Split('.').Last();
        return name.EndsWith("Attribute", StringComparison.Ordinal) ? name[..^"Attribute".Length] : name;
    }

    /// <summary>One line for each directive in a file that hides code: a region, its end, or an #if.</summary>
    private static IEnumerable<string> FindDirectiveProblems(CSharpFiles.CSharpFile file) =>
        from trivia in file.Root.DescendantTrivia(descendIntoTrivia: true)
        let directive = trivia.Kind() switch
        {
            SyntaxKind.RegionDirectiveTrivia => "#region",
            SyntaxKind.EndRegionDirectiveTrivia => "#endregion",
            SyntaxKind.IfDirectiveTrivia => "#if",
            _ => null
        }
        where directive is not null
        select $"{file.Path}:{CSharpFiles.CSharpFile.FindLine(trivia.GetLocation())}: {directive}";
}

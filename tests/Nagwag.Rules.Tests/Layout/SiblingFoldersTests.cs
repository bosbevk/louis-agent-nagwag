using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Nagwag.Rules.Tests.Layout;

/// <summary>
/// Keeps the folders of each project in src/ from using each other in a circle. A folder and its own subfolders may
/// use each other, and test projects are left out.
/// </summary>
public sealed class SiblingFoldersTests
{
    private string _base = "";

    /// <summary>A temporary folder for a planted tree, taken away after each test.</summary>
    [SetUp]
    public void MakeTheBase() => _base = TemporaryFolder.Make();

    /// <summary>Takes the planted tree away, when a test made one.</summary>
    [TearDown]
    public void DeleteTheBase() => TemporaryFolder.Remove(_base);

    /// <summary>No two folders of the repository's projects use each other, directly or round a circle.</summary>
    [Test]
    public void TheRepository_HasNoCycleBetweenSiblingFolders() => Assert.That(Cycles(CSharpFiles.All), Is.Empty);

    /// <summary>Two folders that use each other are named, each use with its line.</summary>
    [Test]
    public void TwoFoldersUsingEachOther_AreNamed()
    {
        Plant("src/Nagwag.A/B/X.cs", "using Nagwag.A.C;\n\nnamespace Nagwag.A.B;\n\npublic class X { }");
        Plant("src/Nagwag.A/C/Y.cs", "using Nagwag.A.B;\n\nnamespace Nagwag.A.C;\n\npublic class Y { }");

        Assert.That(Cycles(CSharpFiles.In(_base)),
            Is.EqualTo(new[]
            {
                "src/Nagwag.A: B, C form a cycle: B uses C at src/Nagwag.A/B/X.cs:1; C uses B at src/Nagwag.A/C/Y.cs:1"
            }));
    }

    /// <summary>Three folders in a circle are named, though no two of them use each other.</summary>
    [Test]
    public void ThreeFoldersInACircle_AreNamed()
    {
        Plant("src/Nagwag.A/B/X.cs", "using Nagwag.A.C;\n\nnamespace Nagwag.A.B;\n\npublic class X { }");
        Plant("src/Nagwag.A/C/Y.cs", "using static Nagwag.A.D.Z;\n\nnamespace Nagwag.A.C;\n\npublic class Y { }");
        Plant("src/Nagwag.A/D/Z.cs",
            "global using Alias = Nagwag.A.B.X;\n\nnamespace Nagwag.A.D;\n\npublic class Z { }");

        Assert.That(Cycles(CSharpFiles.In(_base)), Is.EqualTo(new[]
        {
            string.Join("; ", "src/Nagwag.A: B, C, D form a cycle: B uses C at src/Nagwag.A/B/X.cs:1",
                "C uses D at src/Nagwag.A/C/Y.cs:1", "D uses B at src/Nagwag.A/D/Z.cs:1")
        }));
    }

    /// <summary>A subfolder's use of its parent's sibling counts between the two siblings, here from code.</summary>
    [Test]
    public void ACousinsUse_CountsBetweenTheSiblingsAboveIt()
    {
        Plant("src/Nagwag.P/A/X/F.cs", "using Nagwag.P.B;\n\nnamespace Nagwag.P.A.X;\n\npublic class F { }");
        Plant("src/Nagwag.P/B/G.cs",
            "namespace Nagwag.P.B;\n\npublic class G\n{\n    Nagwag.P.A.X.F f = Nagwag.P.A.X.F.Make();\n}");

        Assert.That(Cycles(CSharpFiles.In(_base)),
            Is.EqualTo(new[]
            {
                string.Join("; ", "src/Nagwag.P: A, B form a cycle: A uses B at src/Nagwag.P/A/X/F.cs:1",
                    "B uses A at src/Nagwag.P/B/G.cs:5")
            }));
    }

    /// <summary>A use written with global:: in front is a use too, and is named with its line.</summary>
    [Test]
    public void AUseSpelledWithGlobal_IsNamed()
    {
        Plant("src/Nagwag.A/B/X.cs", "using Nagwag.A.C;\n\nnamespace Nagwag.A.B;\n\npublic class X { }");
        Plant("src/Nagwag.A/C/Y.cs",
            "namespace Nagwag.A.C;\n\npublic class Y\n{\n    global::Nagwag.A.B.X f = new();\n}");

        Assert.That(Cycles(CSharpFiles.In(_base)),
            Is.EqualTo(new[]
            {
                "src/Nagwag.A: B, C form a cycle: B uses C at src/Nagwag.A/B/X.cs:1; C uses B at src/Nagwag.A/C/Y.cs:5"
            }));
    }

    /// <summary>A folder and its own subfolder, or the project's root, may use each other.</summary>
    [Test]
    public void AFolderAndItsSubfolder_MayUseEachOther()
    {
        Plant("src/Nagwag.A/B/X.cs", "using Nagwag.A;\nusing Nagwag.A.B.Sub;\n\nnamespace Nagwag.A.B;\n\nclass X { }");
        Plant("src/Nagwag.A/B/Sub/Y.cs", "using Nagwag.A.B;\n\nnamespace Nagwag.A.B.Sub;\n\nclass Y { }");
        Plant("src/Nagwag.A/R.cs", "using Nagwag.A.B;\n\nnamespace Nagwag.A;\n\nclass R { }");

        Assert.That(Cycles(CSharpFiles.In(_base)), Is.Empty);
    }

    /// <summary>A cycle in a test project is left out, while the same one in src/ is named.</summary>
    [Test]
    public void ACycleInATestProject_IsLeftOut()
    {
        foreach (string top in new[] { "src", "tests" })
        {
            Plant($"{top}/Nagwag.A/B/X.cs", "using Nagwag.A.C;\n\nnamespace Nagwag.A.B;\n\nclass X { }");
            Plant($"{top}/Nagwag.A/C/Y.cs", "using Nagwag.A.B;\n\nnamespace Nagwag.A.C;\n\nclass Y { }");
        }

        Assert.That(Cycles(CSharpFiles.In(_base)),
            Is.EqualTo(new[]
            {
                "src/Nagwag.A: B, C form a cycle: B uses C at src/Nagwag.A/B/X.cs:1; C uses B at src/Nagwag.A/C/Y.cs:1"
            }));
    }

    /// <summary>A name in a string, a comment or a cref is no use: only the using's line is named.</summary>
    [Test]
    public void ANameInAStringOrAComment_IsNoUse()
    {
        Plant("src/Nagwag.A/B/X.cs", "using Nagwag.A.C;\n\nnamespace Nagwag.A.B;\n\npublic class X { }");
        Plant("src/Nagwag.A/C/Y.cs", string.Join('\n', "using Nagwag.A.B;", "namespace Nagwag.A.C;",
            "/// <see cref=\"Nagwag.A.B.X\"/>", "public class Y { string s = \"Nagwag.A.B.X\"; } // Nagwag.A.B.X"));

        Assert.That(Cycles(CSharpFiles.In(_base)),
            Is.EqualTo(new[]
            {
                "src/Nagwag.A: B, C form a cycle: B uses C at src/Nagwag.A/B/X.cs:1; C uses B at src/Nagwag.A/C/Y.cs:1"
            }));
    }

    /// <summary>Writes a C# file into the planted tree.</summary>
    private void Plant(string path, string code)
    {
        string full = Path.Combine(_base, path);
        Directory.CreateDirectory(Path.GetDirectoryName(full)!);
        File.WriteAllText(full, code);
    }

    /// <summary>One line for each group of sibling folders in src/ that use each other round a circle.</summary>
    private static List<string> Cycles(IReadOnlyList<CSharpFiles.CSharpFile> files)
    {
        var source = files.Where(file =>
                file.Path.StartsWith($"{RepositoryFiles.SourceFolder}/", StringComparison.Ordinal))
            .ToList();
        var folders = source.SelectMany(file => FolderAndParents(Folder(file.Path))).ToHashSet();

        return source.SelectMany(file => Uses(file, folders))
            .GroupBy(use => use.Parent)
            .OrderBy(under => under.Key, StringComparer.Ordinal)
            .SelectMany(under => CyclesUnder(under.Key, under.ToList()))
            .ToList();
    }

    /// <summary>
    /// The uses a file makes of folders in its own project that aren't its own folder, one of its parents or one of
    /// its subfolders, each counted between the two children of their nearest common parent.
    /// </summary>
    private static IEnumerable<Use> Uses(CSharpFiles.CSharpFile file, HashSet<string> folders)
    {
        if (!file.Root.DescendantNodes().OfType<BaseNamespaceDeclarationSyntax>().Any()) yield break;

        string[] from = Folder(file.Path).Split('/');
        string project = from[1];
        foreach (var name in NamesWrittenOut(file.Root))
        {
            string spelled = Spelled(name);
            if (spelled != project && !spelled.StartsWith($"{project}.", StringComparison.Ordinal)) continue;

            string[] to = FolderOf(spelled[project.Length..].Split('.', StringSplitOptions.RemoveEmptyEntries),
                from.Take(2), folders);
            int shared = from.Zip(to).TakeWhile(pair => pair.First == pair.Second).Count();
            if (shared == from.Length || shared == to.Length) continue;

            int line = name.GetLocation().GetLineSpan().StartLinePosition.Line + 1;
            yield return new Use(string.Join('/', from.Take(shared)), from[shared], to[shared], $"{file.Path}:{line}");
        }
    }

    /// <summary>
    /// Every name written out from Nagwag's root, in a using or in code, whole: `Nagwag.A.B.X` once, never its parts.
    /// The file's own namespace is left out, and a string, a comment or a cref is no name in the tree.
    /// </summary>
    private static IEnumerable<SyntaxNode> NamesWrittenOut(SyntaxNode root) =>
        root.DescendantNodes().OfType<IdentifierNameSyntax>()
            .Where(identifier => identifier.Identifier.ValueText == "Nagwag")
            .Select(Whole)
            .Where(name => name.Parent is not BaseNamespaceDeclarationSyntax);

    /// <summary>The longest dotted name that starts at this `Nagwag`, `global::` in front or not.</summary>
    private static SyntaxNode Whole(IdentifierNameSyntax nagwag)
    {
        SyntaxNode name = nagwag.Parent is AliasQualifiedNameSyntax global ? global : nagwag;
        while (name.Parent is QualifiedNameSyntax qualified && qualified.Left == name
               || name.Parent is MemberAccessExpressionSyntax access && access.Expression == name)
            name = name.Parent;
        return name;
    }

    /// <summary>A dotted name's parts joined by dots, with no generic arguments and no `global::`.</summary>
    private static string Spelled(SyntaxNode name) => name switch
    {
        QualifiedNameSyntax qualified => $"{Spelled(qualified.Left)}.{qualified.Right.Identifier.ValueText}",
        MemberAccessExpressionSyntax access => $"{Spelled(access.Expression)}.{access.Name.Identifier.ValueText}",
        _ => "Nagwag",
    };

    /// <summary>
    /// The deepest folder of the project the name's parts lead to, as its path's parts. A type's name or a member's
    /// after the namespace is no folder, so it stops there.
    /// </summary>
    private static string[] FolderOf(string[] parts, IEnumerable<string> project, HashSet<string> folders)
    {
        var path = project.Concat(parts).ToArray();
        int length = path.Length;
        while (length > 2 && !folders.Contains(string.Join('/', path.Take(length)))) length--;
        return path.Take(length).ToArray();
    }

    /// <summary>
    /// Each group of sibling folders under one parent that reach one another through their uses, named with every
    /// use between them. A folder is in a cycle when its uses lead back to it.
    /// </summary>
    private static IEnumerable<string> CyclesUnder(string parent, List<Use> uses)
    {
        var next = uses.ToLookup(use => use.From, use => use.To);
        var reach = next.ToDictionary(folder => folder.Key, folder => Reachable(folder.Key, next));

        return reach.Keys
            .Where(folder => reach[folder].Contains(folder))
            .Select(folder => reach[folder]
                .Where(other => reach.TryGetValue(other, out var back) && back.Contains(folder))
                .Order(StringComparer.Ordinal).ToList())
            .DistinctBy(group => string.Join(',', group))
            .OrderBy(group => group[0], StringComparer.Ordinal)
            .Select(group => Described(parent, group, uses));
    }

    /// <summary>Every folder a folder's uses lead to, through any number of steps.</summary>
    private static HashSet<string> Reachable(string start, ILookup<string, string> next)
    {
        var seen = new HashSet<string>();
        var waiting = new Stack<string>(next[start]);
        while (waiting.TryPop(out var folder))
        {
            if (!seen.Add(folder)) continue;
            foreach (string each in next[folder]) waiting.Push(each);
        }

        return seen;
    }

    /// <summary>A cycle's line: its parent, its folders, and each use between two of them with where it is.</summary>
    private static string Described(string parent, List<string> group, List<Use> uses)
    {
        var between = uses.Where(use => group.Contains(use.From) && group.Contains(use.To))
            .GroupBy(use => (use.From, use.To))
            .OrderBy(pair => pair.Key.From, StringComparer.Ordinal)
            .ThenBy(pair => pair.Key.To, StringComparer.Ordinal)
            .Select(pair =>
                $"{pair.Key.From} uses {pair.Key.To} at {string.Join(", ", pair.Select(use => use.Where).Distinct())}");
        return $"{parent}: {string.Join(", ", group)} form a cycle: {string.Join("; ", between)}";
    }

    /// <summary>The folder a file is in, from the repository's root.</summary>
    private static string Folder(string path) => path[..path.LastIndexOf('/')];

    /// <summary>A folder and each folder above it, up to its project's own.</summary>
    private static IEnumerable<string> FolderAndParents(string folder)
    {
        for (string each = folder; each.Contains('/'); each = Folder(each)) yield return each;
    }

    /// <summary>One use of a sibling folder, counted under the parent the two folders share.</summary>
    private sealed record Use(string Parent, string From, string To, string Where);
}

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace Nagwag.Rules.Tests.Layout;

/// <summary>
/// Every C# file under src/ and tests/, found once and parsed only when a rule test reads it. Syntax only: no
/// compilation and no meaning of names.
/// </summary>
public static class CSharpFiles
{
    private static readonly Lazy<IReadOnlyList<CSharpFile>> Repository = new(() => In(RepositoryFiles.FindRoot()));

    /// <summary>The repository's own files.</summary>
    public static IReadOnlyList<CSharpFile> All => Repository.Value;

    /// <summary>The files under src/ and tests/ of the given root, in path order. A planted tree uses this.</summary>
    public static IReadOnlyList<CSharpFile> In(string root) =>
        new[] { RepositoryFiles.SourceFolder, RepositoryFiles.TestsFolder }
            .Select(top => Path.Combine(root, top))
            .Where(Directory.Exists)
            .SelectMany(top => RepositoryFiles.EnumerateFiles(top, "*.cs"))
            .Select(file => new CSharpFile(RepositoryFiles.PathFromRoot(root, file), file))
            .OrderBy(file => file.Path, StringComparer.Ordinal)
            .ToList();

    /// <summary>
    /// One C# file: its path from the repository's root with forward slashes, and its syntax tree, parsed the first
    /// time a test asks for it. It is parsed with no preprocessor symbols, which is how the build reads it since
    /// <see cref="HiddenCodeTests"/> lets no `#if` in.
    /// </summary>
    public sealed record CSharpFile(string Path, string FullPath)
    {
        private readonly Lazy<SyntaxNode> _root = new(() =>
            CSharpSyntaxTree.ParseText(File.ReadAllText(FullPath)).GetRoot());

        /// <summary>The file's syntax tree.</summary>
        public SyntaxNode Root => _root.Value;

        /// <summary>Whether it sits in an .IntegrationTests project, the first folder under tests/.</summary>
        public bool IsInIntegrationProject =>
            Path.Split('/')[1].EndsWith(".IntegrationTests", StringComparison.Ordinal);

        /// <summary>The line a place in a file starts on, counted from one.</summary>
        public static int FindLine(Location location) => location.GetLineSpan().StartLinePosition.Line + 1;
    }
}

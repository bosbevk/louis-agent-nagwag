using LouisAgent.Diagrams.Engine.Svg;
using LouisAgent.Diagrams.Sources;

namespace Nagwag.DocDiagrams;

/// <summary>
/// Finds the pictures in Nagwag's docs and keeps each one's SVG what its JSON draws: a picture's JSON sits in a
/// <c>diagrams</c> folder beside its doc, and its SVG beside the JSON.
/// </summary>
public static class DiagramSync
{
    /// <summary>The name of the folder a doc's pictures sit in.</summary>
    public const string Folder = "diagrams";

    /// <summary>The folder every doc of Nagwag's is under.</summary>
    public const string DocsFolder = "docs";

    /// <summary>Every picture's JSON file in a <c>diagrams</c> folder under the docs, in order of path.</summary>
    public static IReadOnlyList<string> Find(string docsRoot) =>
    [
        .. Directory.EnumerateDirectories(docsRoot, Folder, SearchOption.AllDirectories)
            .SelectMany(folder => Directory.EnumerateFiles(folder, "*.json"))
            .Order(StringComparer.Ordinal)
    ];

    /// <summary>
    /// Draws one picture in the docs' frame, with its title bar and note bar, and writes its SVG only when it differs
    /// from what is there, line endings aside, since a Windows checkout keeps its own. A check run writes nothing
    /// and only says the picture is stale.
    /// </summary>
    public static SyncOutcome Sync(string json, bool check)
    {
        string drawn = DiagramRenderers.RenderTitled(DiagramReader.Read(File.ReadAllText(json)));
        string svg = Path.ChangeExtension(json, ".svg");
        bool same = File.Exists(svg) && File.ReadAllText(svg).ReplaceLineEndings("\n") == drawn;
        if (same) return SyncOutcome.Unchanged;
        if (check) return SyncOutcome.Stale;
        File.WriteAllText(svg, drawn);
        return SyncOutcome.Written;
    }
}

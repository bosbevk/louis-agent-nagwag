using LouisAgent.Abstractions.Messages;
using Nagwag.DocDiagrams.Messages;
using Nagwag.DocDiagrams.Messages.Holes;

namespace Nagwag.DocDiagrams;

/// <summary>
/// The folder the tool draws, and the folder its pictures are named from. It is Nagwag's own docs unless the tool is
/// given another folder with <c>--docs</c>.
/// </summary>
public sealed record DrawnFolder(string Docs, string Root)
{
    /// <summary>The option that gives the tool a folder to draw.</summary>
    public const string Option = "--docs";

    /// <summary>The file that marks the top of the repository.</summary>
    private const string SolutionFile = "Nagwag.slnx";

    /// <summary>
    /// Works out the folder from the tool's arguments, and refuses with a message that says why when it can't: no
    /// folder after the option, a folder that isn't there, or no repository above where the tool runs.
    /// </summary>
    public static DrawnFolder From(string[] arguments, string startFolder)
    {
        int at = Array.IndexOf(arguments, Option);
        if (at < 0) return InRepository(startFolder);

        bool hasValue = at + 1 < arguments.Length && !arguments[at + 1].StartsWith("--", StringComparison.Ordinal);
        if (!hasValue) throw new ArgumentException(MessageText.Template(DocDiagramsUserText.NoDocsValue));

        string docs = Path.GetFullPath(arguments[at + 1], startFolder);
        if (!Directory.Exists(docs))
        {
            var missing = new NoDocsFolderHoles(docs);
            throw Refused(DocDiagramsUserText.NoDocsFolder, missing);
        }

        return new DrawnFolder(docs, Path.GetDirectoryName(docs) ?? docs);
    }

    /// <summary>The docs of the repository found upward from where the tool runs.</summary>
    private static DrawnFolder InRepository(string startFolder)
    {
        for (var dir = new DirectoryInfo(startFolder); dir is not null; dir = dir.Parent)
        {
            if (!File.Exists(Path.Combine(dir.FullName, SolutionFile))) continue;

            return new DrawnFolder(Path.Combine(dir.FullName, DiagramSync.DocsFolder), dir.FullName);
        }

        var missingSolution = new NoSolutionHoles(startFolder, SolutionFile);
        throw Refused(DocDiagramsUserText.NoSolution, missingSolution);
    }

    /// <summary>The refusal the tool prints, with the message's holes filled.</summary>
    private static ArgumentException Refused(DocDiagramsUserText text, object holes) =>
        new(MessageText.Format(text, holes));
}

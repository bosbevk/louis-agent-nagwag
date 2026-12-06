using System.Globalization;
using LouisAgent.Abstractions.Messages;
using Nagwag.DocDiagrams;
using Nagwag.DocDiagrams.Messages;
using Nagwag.DocDiagrams.Messages.Holes;

// Draws every picture in Nagwag's docs: each docs/**/diagrams/*.json becomes the SVG beside it, written only when it
// changed. Run it after changing a picture's JSON, and commit what it writes.
//
//   dotnet run --project src/Nagwag.DocDiagrams
const string solutionFile = "Nagwag.slnx";

CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
string repoRoot = FindRepoRoot();

var counts = Enum.GetValues<SyncOutcome>().ToDictionary(outcome => outcome, _ => 0);
int failed = 0;
foreach (string json in DiagramSync.Find(Path.Combine(repoRoot, DiagramSync.DocsFolder)))
{
    string relative = Path.GetRelativePath(repoRoot, json).Replace('\\', '/');
    try
    {
        var outcome = DiagramSync.Sync(json);
        counts[outcome]++;
        if (outcome != SyncOutcome.Written) continue;
        var written = new WrittenHoles(Path.ChangeExtension(relative, ".svg"));
        Console.WriteLine(MessageText.Format(DocDiagramsUserText.Written, written));
    }
    // The reader refuses a JSON it can't draw, saying why; the rest are still drawn, and the run fails at the end.
    catch (InvalidDataException ex)
    {
        failed++;
        var unreadable = new UnreadableHoles(relative, ex.Message);
        Console.Error.WriteLine(MessageText.Format(DocDiagramsUserText.Unreadable, unreadable));
    }
}

var summary = new SummaryHoles(counts[SyncOutcome.Written], counts[SyncOutcome.Unchanged], failed);
Console.WriteLine(MessageText.Format(DocDiagramsUserText.Summary, summary));
return failed == 0 ? 0 : 1;

// The folder holding Nagwag's solution, found upward from where the tool runs.
static string FindRepoRoot()
{
    var dir = new DirectoryInfo(Directory.GetCurrentDirectory());
    while (!File.Exists(Path.Combine(dir.FullName, solutionFile))) dir = dir.Parent!;
    return dir.FullName;
}

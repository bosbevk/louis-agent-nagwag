using System.Globalization;
using LouisAgent.Abstractions.Messages;
using Nagwag.DocDiagrams;
using Nagwag.DocDiagrams.Messages;
using Nagwag.DocDiagrams.Messages.Holes;

// Draws every picture in Nagwag's docs: each docs/**/diagrams/*.json becomes the SVG beside it, written only when it
// changed. Run it after changing a picture's JSON, and commit what it writes; --check writes nothing and fails naming
// each stale picture, so a review can see that every SVG is what its JSON draws.
//
//   dotnet run --project src/Nagwag.DocDiagrams [-- --check]
const string solutionFile = "Nagwag.slnx", checkOption = "--check";

CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
bool check = args.Contains(checkOption);
string repoRoot = FindRepoRoot();

var counts = Enum.GetValues<SyncOutcome>().ToDictionary(outcome => outcome, _ => 0);
int failed = 0;
foreach (string json in DiagramSync.Find(Path.Combine(repoRoot, DiagramSync.DocsFolder)))
{
    string relative = Path.GetRelativePath(repoRoot, json).Replace('\\', '/');
    try
    {
        var outcome = DiagramSync.Sync(json, check);
        counts[outcome]++;
        Report(outcome, relative);
    }
    // The reader refuses a JSON it can't draw, saying why; the rest are still drawn, and the run fails at the end.
    catch (InvalidDataException ex)
    {
        failed++;
        var unreadable = new UnreadableHoles(relative, ex.Message);
        Console.Error.WriteLine(MessageText.Format(DocDiagramsUserText.Unreadable, unreadable));
    }
}

var summary = new SummaryHoles(counts[SyncOutcome.Written], counts[SyncOutcome.Unchanged], counts[SyncOutcome.Stale],
    failed);
Console.WriteLine(MessageText.Format(DocDiagramsUserText.Summary, summary));
return counts[SyncOutcome.Stale] + failed == 0 ? 0 : 1;

// Says what happened to one picture: a written SVG on the output, a stale one on the errors, nothing when unchanged.
static void Report(SyncOutcome outcome, string relative)
{
    if (outcome == SyncOutcome.Unchanged) return;

    string svg = Path.ChangeExtension(relative, ".svg");
    if (outcome == SyncOutcome.Written)
    {
        var written = new WrittenHoles(svg);
        Console.WriteLine(MessageText.Format(DocDiagramsUserText.Written, written));
        return;
    }

    var stale = new StaleHoles(svg);
    Console.Error.WriteLine(MessageText.Format(DocDiagramsUserText.Stale, stale));
}

// The folder holding Nagwag's solution, found upward from where the tool runs.
static string FindRepoRoot()
{
    var dir = new DirectoryInfo(Directory.GetCurrentDirectory());
    while (!File.Exists(Path.Combine(dir.FullName, solutionFile))) dir = dir.Parent!;
    return dir.FullName;
}

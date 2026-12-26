using LouisAgent.Abstractions.Messages;
using LouisAgent.Core.Usage.Records;
using LouisAgent.Core.Usage.Reports;
using Nagwag.Bench.Checks.Messages;
using Nagwag.Bench.Checks.Messages.Holes.Verdicts;

namespace Nagwag.Bench.Checks.Kept;

/// <summary>Tells the person, on this screen, what a run of any kind cost and where it is kept.</summary>
public sealed class RunEnding(TextWriter screen)
{
    /// <summary>
    /// Says what these requests cost, how many failed beside them, and where the run is kept, if it could be.
    /// </summary>
    public void Tell<TRun>(TRun run, IReadOnlyList<UsageRecord> requests, RunFile<TRun> file)
        where TRun : class, IKeptRun<TRun>
    {
        screen.WriteLine();
        screen.WriteLine(UsageText.Summary(requests, run.ShownIn));
        if (run.FailedRequests > 0)
        {
            var failed = new RequestsFailedHoles(run.FailedRequests);
            screen.WriteLine(MessageText.Format(ChecksUserText.RequestsFailed, failed));
        }

        // A run that couldn't be saved says so in its verdict already.
        if (!file.Holds(run)) return;
        var kept = new KeptInHoles(file.FullPath);
        screen.WriteLine(MessageText.Format(ChecksUserText.KeptIn, kept));
    }
}

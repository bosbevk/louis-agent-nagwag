using Nagwag.Bench.Checks.Evals;
using Nagwag.Bench.Checks.Judging.Marks;
using Nagwag.Bench.Checks.Judging.Trial.Files;
using Nagwag.Bench.Checks.Kept;

namespace Nagwag.Bench.Checks.Judging.Trial;

/// <summary>
/// Tries the judge on answers whose right marks are known, before anyone believes a mark it gives to the agent.
/// </summary>
public sealed class JudgeTrial(LiveJudge judge, TextWriter screen)
{
    /// <summary>The most a trial on every answer may spend, in US dollars.</summary>
    public const decimal MostUsdForAll = 0.15m;

    /// <summary>The most a trial on what one conversation is asked may spend, in US dollars.</summary>
    public const decimal MostUsdForOne = 0.03m;

    private readonly JudgeReport _report = new(screen);

    /// <summary>
    /// Has the judge mark these answers, keeps the run in its file after every mark, and gives it back. Once this stop
    /// comes nothing more is asked, and the run ends with what it has.
    /// </summary>
    public async Task<TrialRun> RunAsync(AskedJudging asked, CancellationToken stopping = default)
    {
        var run = TrialRun.Of(asked, judge.ShownIn, TimeProvider.System.GetUtcNow());
        // Saved before anything is asked: a folder that can't be written to is found while nothing is spent.
        var file = new RunFile<TrialRun>(EvalsSettings.JudgedFolder, run);
        run = file.Save(run);

        using var marking = new Marking(judge, asked.MostUsd);
        if (run.Stopped is null) _report.TellStart(run, marking.Limit);
        foreach (var example in asked.Examples)
        {
            if (run.Stopped is not null) break;

            run = file.Save(await MarkAsync(run, example, marking, stopping));
        }

        _report.TellEnd(run, marking.Requests, file);
        return run;
    }

    /// <summary>The run with what came of this answer in it, or with why nothing more is asked.</summary>
    private async Task<TrialRun> MarkAsync(TrialRun run, TrialExample example, Marking marking,
        CancellationToken stopping)
    {
        var ask = example.ToAsk();
        var given = await marking.MarkAsync(ask, stopping);

        run = run with { FailedRequests = marking.FailedRequests };
        if (marking.Requests.Count > 0) run = run with { Usage = marking.Usage };
        if (marking.Stopped is { } why) return run.Stop(why);

        run = run.With(new TrialMark(example.Conversation, example.Met, CriterionMark.Of(ask, given)));
        _report.TellLastMark(run, example);
        return run;
    }
}

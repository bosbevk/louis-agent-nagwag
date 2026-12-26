using Nagwag.Bench.Checks.Evals;
using Nagwag.Bench.Checks.Judging.Marks;
using Nagwag.Bench.Checks.Judging.Runs.Plays;
using Nagwag.Bench.Checks.Kept;

namespace Nagwag.Bench.Checks.Judging.Runs;

/// <summary>
/// Has the judge mark plays of the agent that were kept, and tells what it made of each. It plays nothing itself, and
/// leaves the file they came from as it is.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0134-an-eval-is-one-file-of-conversations.md">the framework's ADR 0134: an eval is one file of conversations</seealso>
public sealed class JudgeRun(LiveJudge judge, TextWriter screen)
{
    /// <summary>The most it may spend on the plays of one conversation, in US dollars.</summary>
    public const decimal MostUsd = 0.05m;

    private readonly JudgedRunReport _report = new(screen);

    /// <summary>
    /// Has the judge mark these plays, keeps the run in its file after every mark, and gives it back. Once this stop
    /// comes nothing more is asked, and the run ends with what it has.
    /// </summary>
    public async Task<JudgedRun> RunAsync(KeptPlays plays, CancellationToken stopping = default)
    {
        var run = JudgedRun.Of(plays, judge.ShownIn, TimeProvider.System.GetUtcNow());
        // Saved before anything is asked: a folder that can't be written to is found while nothing is spent.
        var file = new RunFile<JudgedRun>(EvalsSettings.JudgedFolder, run);
        run = file.Save(run);

        using var marking = new Marking(judge, MostUsd);
        if (run.Stopped is null) _report.TellStart(run, plays, marking.Limit);
        foreach (var question in plays.FindQuestions())
        {
            if (run.Stopped is not null) break;

            run = file.Save(await MarkAsync(run, question, marking, stopping));
        }

        _report.TellEnd(run, marking.Requests, file);
        return run;
    }

    /// <summary>The run with what came of this question in it, or with why nothing more is asked.</summary>
    private async Task<JudgedRun> MarkAsync(JudgedRun run, PlayQuestion question, Marking marking,
        CancellationToken stopping)
    {
        var given = await marking.MarkAsync(question.Ask, stopping);

        run = run with { FailedRequests = marking.FailedRequests };
        if (marking.Requests.Count > 0) run = run with { Usage = marking.Usage };
        if (marking.Stopped is { } why) return run.Stop(why);

        run = run.With(PlayMark.Of(question, given));
        _report.TellLastMark(run);
        return run;
    }
}

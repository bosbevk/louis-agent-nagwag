using LouisAgent.Abstractions.Messages;
using LouisAgent.Choices;
using LouisAgent.Core.Usage.Records;
using Nagwag.Bench.Checks.Evals.Records;
using Nagwag.Bench.Checks.Judging.Trial;
using Nagwag.Bench.Checks.Judging.Trial.Files;
using Nagwag.Bench.Checks.Kept;
using Nagwag.Bench.Checks.Messages;
using Nagwag.Bench.Checks.Messages.Holes.Judging;
using Nagwag.Bench.Checks.Messages.Holes.Judging.Marks;
using Nagwag.Bench.Checks.Messages.Holes.Judging.Verdicts;

namespace Nagwag.Bench.Checks.Judging;

/// <summary>
/// Tells the person how the judge does, on this screen, while it is tried on known answers and when that is over.
/// </summary>
public sealed class JudgeReport(TextWriter screen)
{
    private readonly RunEnding _ending = new(screen);

    /// <summary>Says which model is about to judge, how many answers, and what it may cost.</summary>
    public void TellStart(TrialRun run, string limit)
    {
        var starts = new TrialStartsHoles(run.Model, run.Thinking.Wire(), run.Planned, limit);
        screen.WriteLine(MessageText.Format(JudgeUserText.TrialStarts, starts));
        screen.WriteLine();
    }

    /// <summary>
    /// Says what the judge made of this last answer, always with its reason, and of a wrong mark why the other is
    /// right.
    /// </summary>
    public void TellLastMark(TrialRun run, TrialExample example)
    {
        var mark = run.Marks[^1];
        screen.WriteLine(Describe(run, mark));
        if (mark.Given.Met is null) return;

        var says = new JudgeSaysHoles(VisibleText.Escape(mark.Given.Reason ?? ""));
        screen.WriteLine(MessageText.Format(JudgeUserText.JudgeSays, says));
        if (!mark.IsWrong()) return;

        var why = new WhyItShouldBeHoles(example.Why);
        screen.WriteLine(MessageText.Format(JudgeUserText.WhyItShouldBe, why));
    }

    /// <summary>
    /// Says what the trial came to, by the numbers of the answers that got no mark or the wrong one, what these
    /// requests cost, and where it is all kept.
    /// </summary>
    public void TellEnd(TrialRun run, IReadOnlyList<UsageRecord> requests, RunFile<TrialRun> file)
    {
        screen.WriteLine();
        screen.WriteLine(DescribeVerdict(run));
        _ending.Tell(run, requests, file);
    }

    /// <summary>The run's last mark in a line: right, wrong, or none.</summary>
    private static string Describe(TrialRun run, TrialMark mark)
    {
        var number = run.Marks.Count;
        if (mark.Given.Met is not { } met)
        {
            var none = new NotMarkedHoles(number, run.Planned, mark.Conversation);
            return MessageText.Format(JudgeUserText.NotMarked, none);
        }

        if (mark.IsWrong())
        {
            var wrong = new MarkedWrongHoles(number, run.Planned, mark.Conversation, InWords(met),
                InWords(mark.ShouldBeMet));
            return MessageText.Format(JudgeUserText.MarkedWrong, wrong);
        }

        var right = new MarkedRightHoles(number, run.Planned, mark.Conversation, InWords(met));
        return MessageText.Format(JudgeUserText.MarkedRight, right);
    }

    /// <summary>A mark as a person reads it.</summary>
    internal static string InWords(bool met) => MessageText.Format(met ? JudgeUserText.Met : JudgeUserText.NotMet);

    /// <summary>The verdict in words.</summary>
    private static string DescribeVerdict(TrialRun run) => run.Verdict switch
    {
        EvalVerdict.Passed => DescribePassed(run),
        EvalVerdict.Missed => DescribeMissed(run),
        _ => DescribeUnfinished(run)
    };

    /// <summary>Every mark was the right one.</summary>
    private static string DescribePassed(TrialRun run)
    {
        var passed = new TrialPassedHoles(run.Planned);
        return MessageText.Format(JudgeUserText.TrialPassed, passed);
    }

    /// <summary>Which marks were wrong.</summary>
    private static string DescribeMissed(TrialRun run)
    {
        var missed = new TrialMissedHoles(run.Wrong.Count, run.Planned, string.Join(", ", run.Wrong));
        return MessageText.Format(JudgeUserText.TrialMissed, missed);
    }

    /// <summary>How far it came, which answers got no mark, and what stopped it.</summary>
    private static string DescribeUnfinished(TrialRun run)
    {
        List<string> reasons = [];
        if (run.Unmarked.Count > 0)
        {
            var noMark = new GaveNoMarkHoles(string.Join(", ", run.Unmarked));
            reasons.Add(MessageText.Format(JudgeUserText.GaveNoMark, noMark));
        }

        if (run.Stopped is { } stopped) reasons.Add(stopped);

        var unfinished = new TrialNotFinishedHoles(run.Marks.Count - run.Unmarked.Count, run.Planned,
            string.Join('\n', reasons));
        return MessageText.Format(JudgeUserText.TrialNotFinished, unfinished);
    }
}

using LouisAgent.Abstractions.Messages;
using LouisAgent.Choices;
using LouisAgent.Core.Usage.Records;
using Nagwag.Bench.Checks.Evals.Records;
using Nagwag.Bench.Checks.Judging.Runs.Plays;
using Nagwag.Bench.Checks.Kept;
using Nagwag.Bench.Checks.Messages;
using Nagwag.Bench.Checks.Messages.Holes.Judged;
using Nagwag.Bench.Checks.Messages.Holes.Judged.Marks;
using Nagwag.Bench.Checks.Messages.Holes.Judged.Verdicts;

namespace Nagwag.Bench.Checks.Judging.Runs;

/// <summary>Tells the person, on this screen, what the judge makes of the agent's plays.</summary>
public sealed class JudgedRunReport(TextWriter screen)
{
    private readonly RunEnding _ending = new(screen);

    /// <summary>Says which model is about to judge, which plays of which file, and what it may cost.</summary>
    public void TellStart(JudgedRun run, KeptPlays plays, string limit)
    {
        var starts = new JudgingStartsHoles(run.Model, run.Thinking.Wire(), plays.Plays.Count, run.Name, plays.File,
            limit);
        screen.WriteLine(MessageText.Format(JudgedUserText.JudgingStarts, starts));
        screen.WriteLine();
    }

    /// <summary>
    /// Says what the judge made of the last thing it was asked, beside what code found in that play, with the agent's
    /// words to hold it against.
    /// </summary>
    public void TellLastMark(JudgedRun run)
    {
        var mark = run.Marks[^1];
        var facts = MessageText.Format(mark.FactsMet ? JudgedUserText.EveryFactMet : JudgedUserText.AFactMissed);
        var answer = VisibleText.Escape(mark.Answer);
        if (mark.Given.Met is not { } met)
        {
            var none = new PlayNotMarkedHoles(mark.Play, KeptPlays.Wanted, facts, mark.Given.Criterion, answer);
            screen.WriteLine(MessageText.Format(JudgedUserText.PlayNotMarked, none));
            return;
        }

        var marked = new PlayMarkedHoles(mark.Play, KeptPlays.Wanted, JudgeReport.InWords(met), facts,
            mark.Given.Criterion, answer, VisibleText.Escape(mark.Given.Reason ?? ""));
        screen.WriteLine(MessageText.Format(JudgedUserText.PlayMarked, marked));
    }

    /// <summary>Says what the marks came to, what these requests cost, and where it is all kept.</summary>
    public void TellEnd(JudgedRun run, IReadOnlyList<UsageRecord> requests, RunFile<JudgedRun> file)
    {
        screen.WriteLine();
        screen.WriteLine(DescribeVerdict(run));
        _ending.Tell(run, requests, file);
    }

    /// <summary>The verdict in words.</summary>
    private static string DescribeVerdict(JudgedRun run) => run.Verdict switch
    {
        EvalVerdict.Passed => DescribePassed(run),
        EvalVerdict.Missed => DescribeMissed(run),
        _ => DescribeUnfinished(run)
    };

    /// <summary>Every mark is met, and how little that proves.</summary>
    private static string DescribePassed(JudgedRun run)
    {
        var met = new AllMetHoles(run.Planned);
        return MessageText.Format(JudgedUserText.AllMet, met);
    }

    /// <summary>How many marks aren't met, and where to read what was said.</summary>
    private static string DescribeMissed(JudgedRun run)
    {
        var notMet = new SomeNotMetHoles(run.NotMet.Count, run.Planned, List(run.NotMet));
        return MessageText.Format(JudgedUserText.SomeNotMet, notMet);
    }

    /// <summary>How far it came, which plays lack a mark, and what stopped it.</summary>
    private static string DescribeUnfinished(JudgedRun run)
    {
        List<string> reasons = [];
        if (run.Unmarked.Count > 0)
        {
            var noMark = new PlaysWithNoMarkHoles(List(run.Unmarked));
            reasons.Add(MessageText.Format(JudgedUserText.PlaysWithNoMark, noMark));
        }

        if (run.Stopped is { } stopped) reasons.Add(stopped);

        var unfinished = new JudgingNotFinishedHoles(run.Marks.Count - run.Unmarked.Count, run.Planned,
            string.Join('\n', reasons));
        return MessageText.Format(JudgedUserText.JudgingNotFinished, unfinished);
    }

    /// <summary>These plays by their numbers, each once, since one play can be asked about several things.</summary>
    private static string List(IReadOnlyList<int> plays) => string.Join(", ", plays.Distinct());
}

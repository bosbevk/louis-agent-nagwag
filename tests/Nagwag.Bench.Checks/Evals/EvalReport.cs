using LouisAgent.Abstractions.Messages;
using LouisAgent.Choices;
using LouisAgent.Core.Usage.Records;
using LouisAgent.Core.Usage.Reports;
using Nagwag.Bench.Checks.Evals.Records;
using Nagwag.Bench.Checks.Evals.Stops;
using Nagwag.Bench.Checks.Messages;
using Nagwag.Bench.Checks.Messages.Holes;
using Nagwag.Bench.Checks.Messages.Holes.Plays;
using Nagwag.Bench.Checks.Messages.Holes.Verdicts;

namespace Nagwag.Bench.Checks.Evals;

/// <summary>Tells the person how a run goes, on this screen, while it goes and when it is over.</summary>
public sealed class EvalReport(TextWriter screen)
{
    /// <summary>Says what is about to be asked, of which model, how often, and what it may cost.</summary>
    public void TellStart(EvalRunRecord run)
    {
        var starting = new StartingHoles(run.Model, run.Provider, run.Thinking?.Wire(), run.Conversation, run.Planned,
            SpendingLimit.Describe(run.ShownIn));
        screen.WriteLine(MessageText.Format(ChecksUserText.Starting, starting));
        screen.WriteLine();
    }

    /// <summary>Says how the last play went, and of one that missed what it did and what the model said.</summary>
    public void TellLastPlay(EvalRunRecord run)
    {
        var play = run.Plays[^1];
        if (play.Passed)
        {
            var passed = new PlayPassedHoles(run.Plays.Count, run.Planned);
            screen.WriteLine(MessageText.Format(ChecksUserText.PlayPassed, passed));
            return;
        }

        var missed = new PlayMissedHoles(run.Plays.Count, run.Planned);
        screen.WriteLine(MessageText.Format(ChecksUserText.PlayMissed, missed));
        foreach (var mark in play.Missed)
        {
            var fact = new FactMissedHoles(mark.Text, mark.Reason);
            screen.WriteLine(MessageText.Format(ChecksUserText.FactMissed, fact));
        }

        foreach (var turn in play.Turns)
        {
            var said = new SaidHoles(turn.Says, string.Join(" ... ", turn.Played.Said));
            screen.WriteLine(MessageText.Format(ChecksUserText.Said, said));
        }
    }

    /// <summary>
    /// Says what the run came to: how often each fact was met, the verdict, what these requests cost, and where it is
    /// all kept.
    /// </summary>
    public void TellEnd(EvalRunRecord run, IReadOnlyList<UsageRecord> requests, EvalRunFile file)
    {
        if (run.Facts.Count > 0) screen.WriteLine();
        foreach (var fact in run.Facts)
        {
            var met = new FactMetHoles(fact.Fact, fact.Met, fact.Of);
            screen.WriteLine(MessageText.Format(ChecksUserText.FactMet, met));
        }

        screen.WriteLine();
        screen.WriteLine(DescribeVerdict(run));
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

    /// <summary>The verdict in words.</summary>
    private static string DescribeVerdict(EvalRunRecord run) => run.Verdict switch
    {
        EvalVerdict.Passed => DescribePassed(run),
        EvalVerdict.Missed => DescribeMissed(run),
        _ => DescribeUnfinished(run)
    };

    /// <summary>Every fact was met, every time.</summary>
    private static string DescribePassed(EvalRunRecord run)
    {
        var passed = new AllPassedHoles(run.Planned);
        return MessageText.Format(ChecksUserText.AllPassed, passed);
    }

    /// <summary>How many plays missed something.</summary>
    private static string DescribeMissed(EvalRunRecord run)
    {
        var missed = new SomeMissedHoles(run.Plays.Count(play => !play.Passed), run.Planned);
        return MessageText.Format(ChecksUserText.SomeMissed, missed);
    }

    /// <summary>How far it came, and what stopped it.</summary>
    private static string DescribeUnfinished(EvalRunRecord run)
    {
        var unfinished = new NotFinishedHoles(run.Plays.Count, run.Planned, run.Stopped);
        return MessageText.Format(ChecksUserText.NotFinished, unfinished);
    }
}

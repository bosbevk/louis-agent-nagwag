using LouisAgent.Abstractions.Messages;
using LouisAgent.Choices;
using LouisAgent.Core.Usage.Records;
using Nagwag.Bench.Checks.Evals.Records;
using Nagwag.Bench.Checks.Evals.Replay;
using Nagwag.Bench.Checks.Evals.Stops;
using Nagwag.Bench.Checks.Kept;
using Nagwag.Bench.Checks.Messages;
using Nagwag.Bench.Checks.Messages.Holes;
using Nagwag.Bench.Checks.Messages.Holes.Plays;
using Nagwag.Bench.Checks.Messages.Holes.Replays;
using Nagwag.Bench.Checks.Messages.Holes.Sets;
using Nagwag.Bench.Checks.Messages.Holes.Verdicts;

namespace Nagwag.Bench.Checks.Evals;

/// <summary>Tells the person how a run goes, on this screen, while it goes and when it is over.</summary>
public sealed class EvalReport(TextWriter screen)
{
    private readonly RunEnding _ending = new(screen);

    /// <summary>Says which model is about to be asked, how much there is to play, and what it may cost.</summary>
    public void TellStart(EvalRunRecord run, SpendingLimit limit)
    {
        var starting = new StartingHoles(run.Model, run.Provider, run.Thinking?.Wire(), run.Conversations.Count,
            run.Planned, limit.Describe(run.ShownIn));
        screen.WriteLine(MessageText.Format(ChecksUserText.Starting, starting));
    }

    /// <summary>Says which conversation comes next, and how often.</summary>
    public void TellConversation(ConversationRecord conversation)
    {
        var next = new ConversationStartsHoles(conversation.Id, conversation.Planned);
        screen.WriteLine();
        screen.WriteLine(MessageText.Format(ChecksUserText.ConversationStarts, next));
    }

    /// <summary>
    /// Says how this conversation's last play went, and of one that missed what it did and what the model said.
    /// </summary>
    public void TellLastPlay(ConversationRecord conversation)
    {
        var play = conversation.Plays[^1];
        if (play.Passed)
        {
            var passed = new PlayPassedHoles(conversation.Plays.Count, conversation.Planned);
            screen.WriteLine(MessageText.Format(ChecksUserText.PlayPassed, passed));
            return;
        }

        var missed = new PlayMissedHoles(conversation.Plays.Count, conversation.Planned);
        screen.WriteLine(MessageText.Format(ChecksUserText.PlayMissed, missed));
        foreach (var mark in play.Missed)
        {
            // What was seen can hold words of the model's own, as what it said does.
            var fact = new FactMissedHoles(mark.Text, VisibleText.Escape(mark.Reason));
            screen.WriteLine(MessageText.Format(ChecksUserText.FactMissed, fact));
        }

        foreach (var turn in play.Turns)
        {
            var said = new SaidHoles(turn.Says, VisibleText.Escape(string.Join(" ... ", turn.Played.Said)));
            screen.WriteLine(MessageText.Format(ChecksUserText.Said, said));
        }
    }

    /// <summary>
    /// Says what the run came to: each conversation with how often each of its facts was met, the verdict, what these
    /// requests cost, and where it is all kept.
    /// </summary>
    public void TellEnd(EvalRunRecord run, IReadOnlyList<UsageRecord> requests, RunFile<EvalRunRecord> file)
    {
        TellOutcomes(run);
        _ending.Tell(run, requests, file);
    }

    /// <summary>Says each conversation with how often each of its facts was met, and the verdict.</summary>
    public void TellOutcomes(EvalRunRecord run)
    {
        screen.WriteLine();
        foreach (var conversation in run.Conversations)
            TellOutcome(conversation);

        screen.WriteLine();
        screen.WriteLine(DescribeVerdict(run));
    }

    /// <summary>Says which recording is about to be played back, and what that shows and doesn't.</summary>
    public void TellReplay(RecordedPlays recorded)
    {
        var starting = new ReplayStartsHoles(recorded.Conversation.Id, recorded.Plays.Count, recorded.File);
        screen.WriteLine(MessageText.Format(ChecksUserText.ReplayStarts, starting));
    }

    /// <summary>What one conversation came to, or that nothing is known of it.</summary>
    private void TellOutcome(ConversationRecord conversation)
    {
        if (conversation.Plays.Count == 0)
        {
            var unknown = new NotMeasuredHoles(conversation.Id);
            screen.WriteLine(MessageText.Format(ChecksUserText.NotMeasured, unknown));
            return;
        }

        var outcome = new ConversationOutcomeHoles(conversation.Id, conversation.Right, conversation.Plays.Count,
            conversation.Planned);
        screen.WriteLine(MessageText.Format(ChecksUserText.ConversationOutcome, outcome));
        foreach (var fact in conversation.Facts)
        {
            var met = new FactMetHoles(fact.Fact, fact.Met, fact.Of);
            screen.WriteLine(MessageText.Format(ChecksUserText.FactMet, met));
        }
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

    /// <summary>How many plays missed something, and of which conversations.</summary>
    private static string DescribeMissed(EvalRunRecord run)
    {
        List<ConversationRecord> missed =
            [.. run.Conversations.Where(conversation => conversation.Verdict == EvalVerdict.Missed)];
        var holes = new SomeMissedHoles(missed.Sum(conversation => conversation.Plays.Count - conversation.Right),
            run.Planned, string.Join(", ", missed.Select(conversation => conversation.Id)));
        return MessageText.Format(ChecksUserText.SomeMissed, holes);
    }

    /// <summary>How far it came, and what stopped it.</summary>
    private static string DescribeUnfinished(EvalRunRecord run)
    {
        var unfinished = new NotFinishedHoles(run.Measured, run.Planned, run.Stopped);
        return MessageText.Format(ChecksUserText.NotFinished, unfinished);
    }
}

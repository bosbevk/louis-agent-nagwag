using System.ComponentModel;
using LouisAgent.Abstractions.Messages;
using Nagwag.Bench.Checks.Messages.Holes.Judged;
using Nagwag.Bench.Checks.Messages.Holes.Judged.Marks;
using Nagwag.Bench.Checks.Messages.Holes.Judged.Refusals;
using Nagwag.Bench.Checks.Messages.Holes.Judged.Verdicts;

namespace Nagwag.Bench.Checks.Messages;

/// <summary>What the program says to the person who has the judge mark a kept run of the agent.</summary>
public enum JudgedUserText
{
    [Description("""
        The judge is asked nothing about "{Conversation}". These are the conversations it is asked something about:
          {Conversations}
        """)]
    [Holes(typeof(NothingToJudgeHoles))]
    NothingToJudge,

    [Description("""
        The judge can't mark every conversation at once yet. That costs much more, so it waits for a yes of its own.
        Nothing was asked. To have one conversation marked, type its id: judge <id>
        """)]
    AllWaits,

    [Description("""
        There is no kept run of "{Conversation}", so there is nothing to judge and nothing was asked.
        Play it first: evals {Conversation}
        The runs are kept in {Folder}
        """)]
    [Holes(typeof(NoRunKeptHoles))]
    NoRunKept,

    [Description("""
        The newest run of "{Conversation}" can't be read, so nothing was asked. It is {File}
        {Reason}
        A run from before a tool's input was kept is refused in this way too. Play it again: evals {Conversation}
        """)]
    [Holes(typeof(RunNotReadHoles))]
    RunNotRead,

    [Description("""
        The judge marks the first {Wanted} plays of "{Conversation}", and its newest run holds {Plays}.
        So nothing was asked. That run is {File}
        Play it again: evals {Conversation}
        """)]
    [Holes(typeof(TooFewPlaysHoles))]
    TooFewPlays,

    [Description("""
        The eval file has other words for "{Conversation}" now than its newest run was played with.
        So nothing was asked. That run is {File}
        Play it again: evals {Conversation}
        """)]
    [Holes(typeof(OtherTurnsHoles))]
    OtherTurns,

    [Description("""
        About to ask {Model} (thinking {Thinking}) to mark the first {Plays} plays of {Conversation}, as kept in
        {File}
        No agent plays and no Eye is started. It stops by itself once it has spent {Limit}.
        """)]
    [Holes(typeof(JudgingStartsHoles))]
    JudgingStarts,

    [Description("""
        Play {Play} of {Plays}: the judge says {Given}. {Facts}
          It was asked: {Criterion}
          The agent said: {Answer}
          The judge: {Reason}
        """)]
    [Holes(typeof(PlayMarkedHoles))]
    PlayMarked,

    [Description("""
        Play {Play} of {Plays}: no mark. What the judge answered can't be one. {Facts}
          It was asked: {Criterion}
          The agent said: {Answer}
        """)]
    [Holes(typeof(PlayNotMarkedHoles))]
    PlayNotMarked,

    [Description("Every fact was met.")] EveryFactMet,

    [Description("A fact was missed.")] AFactMissed,

    [Description("""
        Passed: all {Marks} marks are met.
        So few plays show that it has no habit of getting this wrong, never that it always gets it right.
        """)]
    [Holes(typeof(AllMetHoles))]
    AllMet,

    [Description("""
        Not passed: {NotMet} of {Marks} marks are "not met", in these plays: {Plays}
        Read what the agent said there before you believe it, since the judge can be wrong too.
        """)]
    [Holes(typeof(SomeNotMetHoles))]
    SomeNotMet,

    [Description("""
        Not finished, so this is no pass and no fail. Marks given: {Marked} of {Marks}.
        {Reason}
        """)]
    [Holes(typeof(JudgingNotFinishedHoles))]
    JudgingNotFinished,

    [Description("The judge gave no mark for something it was asked in these plays: {Plays}")]
    [Holes(typeof(PlaysWithNoMarkHoles))]
    PlaysWithNoMark
}

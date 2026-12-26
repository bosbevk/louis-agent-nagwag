using System.ComponentModel;
using LouisAgent.Abstractions.Messages;
using Nagwag.Bench.Checks.Messages.Holes.Judging;
using Nagwag.Bench.Checks.Messages.Holes.Judging.Marks;
using Nagwag.Bench.Checks.Messages.Holes.Judging.Verdicts;

namespace Nagwag.Bench.Checks.Messages;

/// <summary>What the program says to the person who has the judge asked.</summary>
public enum JudgeUserText
{
    [Description("What the judge costs can't be counted with these settings, so no spending limit could hold.")]
    NoLedger,

    [Description("The judge wasn't asked: no spending limit is set.")]
    NoLimitSet,

    [Description("""
        The trial has nothing for "{Conversation}". These are the conversations it has something for:
          {Conversations}
        """)]
    [Holes(typeof(NothingToTryHoles))]
    NothingToTry,

    [Description("""
        About to ask {Model} (thinking {Thinking}) to mark {Answers} answers, each with a right mark we know.
        No agent plays and no Eye is started. It stops by itself once it has spent {Limit}.
        """)]
    [Holes(typeof(TrialStartsHoles))]
    TrialStarts,

    [Description("{Number} of {Answers}, {Conversation}: right. It says {Given}.")]
    [Holes(typeof(MarkedRightHoles))]
    MarkedRight,

    [Description("{Number} of {Answers}, {Conversation}: wrong. It says {Given}, and it should be {Wanted}.")]
    [Holes(typeof(MarkedWrongHoles))]
    MarkedWrong,

    [Description("{Number} of {Answers}, {Conversation}: no mark. What the judge answered can't be one.")]
    [Holes(typeof(NotMarkedHoles))]
    NotMarked,

    [Description("  The judge: {Reason}")]
    [Holes(typeof(JudgeSaysHoles))]
    JudgeSays,

    [Description("  Why it should be: {Why}")]
    [Holes(typeof(WhyItShouldBeHoles))]
    WhyItShouldBe,

    [Description("met")] Met,

    [Description("not met")] NotMet,

    [Description("Passed: the judge was right about all {Answers} answers.")]
    [Holes(typeof(TrialPassedHoles))]
    TrialPassed,

    [Description("Not passed: the judge was wrong about {Wrong} of {Answers} answers, these: {Numbers}")]
    [Holes(typeof(TrialMissedHoles))]
    TrialMissed,

    [Description("""
        Not finished, so this is no pass and no fail. Marked: {Marked} of {Answers} answers.
        {Reason}
        """)]
    [Holes(typeof(TrialNotFinishedHoles))]
    TrialNotFinished,

    [Description("The judge gave no mark for: {Numbers}")]
    [Holes(typeof(GaveNoMarkHoles))]
    GaveNoMark
}

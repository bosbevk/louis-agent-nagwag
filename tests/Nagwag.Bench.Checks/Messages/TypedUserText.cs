using System.ComponentModel;
using LouisAgent.Abstractions.Messages;
using Nagwag.Bench.Checks.Messages.Holes.Typed.Lines;
using Nagwag.Bench.Checks.Messages.Holes.Typed.Misses;
using Nagwag.Bench.Checks.Messages.Holes.Typed.Runs;
using Nagwag.Bench.Checks.Messages.Holes.Typed.Stops;

namespace Nagwag.Bench.Checks.Messages;

/// <summary>
/// What a run of the typed lines says to the person who started it: how each line went, what was wrong with it, and
/// why the run stopped.
/// </summary>
public enum TypedUserText
{
    [Description("""
        The real command line is open, on a pretend Eye. About to type {Lines} lines into one chat with the real model.
        There is no spending limit here. The run ends after the last line, or when one takes more than {Seconds} s.
        """)]
    [Holes(typeof(TypingStartsHoles))]
    TypingStarts,

    [Description("{Number} of {Lines}, right: {Line}")]
    [Holes(typeof(LineRightHoles))]
    LineRight,

    [Description("{Number} of {Lines}, WRONG: {Line}")]
    [Holes(typeof(LineWrongHoles))]
    LineWrong,

    [Description("  {Miss}")]
    [Holes(typeof(MissHoles))]
    Miss,

    [Description("""
          The screen showed:
        {Screen}

        """)]
    [Holes(typeof(ScreenShownHoles))]
    ScreenShown,

    [Description("It asked to run {Call}, which this line doesn't call for, and got a no.")]
    [Holes(typeof(UnexpectedCallHoles))]
    UnexpectedCall,

    [Description("It never asked to run {Call}.")]
    [Holes(typeof(NeverAskedHoles))]
    NeverAsked,

    [Description("The head got {Got}. Right is {Right}.")]
    [Holes(typeof(HeadWrongHoles))]
    HeadWrong,

    [Description("no order")] NoOrder,

    [Description("It never used {Tool}.")]
    [Holes(typeof(ToolNotUsedHoles))]
    ToolNotUsed,

    [Description("It used {Tool}, which this line has no need of.")]
    [Holes(typeof(ToolNotNeededHoles))]
    ToolNotNeeded,

    [Description("Its words hold none of these: {Words}.")]
    [Holes(typeof(NotSaidHoles))]
    NotSaid,

    [Description("It ended without a word.")]
    NothingSaid,

    [Description("The program never told the person what it should.")]
    NotNoted,

    [Description("Passed: all {Lines} lines went right.")]
    [Holes(typeof(AllRightHoles))]
    AllRight,

    [Description("Not passed: {Wrong} of {Lines} lines went wrong.")]
    [Holes(typeof(SomeWrongHoles))]
    SomeWrong,

    [Description("""
        Not finished, so this is no pass and no fail. Lines typed and judged: {Judged}.
        {Reason}
        """)]
    [Holes(typeof(StoppedShortHoles))]
    StoppedShort,

    [Description("The command line was still busy after {Seconds} s, so the run stopped.")]
    [Holes(typeof(TooSlowHoles))]
    TooSlow,

    [Description("""
        The chat never opened, so nothing was asked. What the command line wrote:
        {Written}
        """)]
    [Holes(typeof(NeverOpenedHoles))]
    NeverOpened,

    [Description("The command line ended the chat by itself.")]
    ChatEnded,

    [Description("""
        The chat broke off with an error. Check that this computer is online, then the key and the account.
        The error's own words aren't shown, since they can repeat the key.
        """)]
    TurnFailed,

    [Description("""
        The answers typed no longer match what the command line did, so nothing more was typed.
        The model may have written words that look like a question or like the prompt.
        After "{Line}" the screen showed:
        {Screen}
        """)]
    [Holes(typeof(OutOfStepHoles))]
    OutOfStep,

    [Description("The command line didn't end. Its process id is {Id}, so you can end it yourself.")]
    [Holes(typeof(StillRunsHoles))]
    StillRuns,

    [Description("What it cost isn't shown, since the chat never got to say. The usage ledger, with the logs, has it.")]
    CostNotShown
}

using System.ComponentModel;
using LouisAgent.Abstractions.Messages;
using Nagwag.Bench.Checks.Messages.Holes;
using Nagwag.Bench.Checks.Messages.Holes.Plays;
using Nagwag.Bench.Checks.Messages.Holes.Sets;
using Nagwag.Bench.Checks.Messages.Holes.Stops;
using Nagwag.Bench.Checks.Messages.Holes.Verdicts;

namespace Nagwag.Bench.Checks.Messages;

/// <summary>
/// What the program says to the person who started it: what it will ask, how each play went, and why it stopped.
/// </summary>
public enum ChecksUserText
{
    [Description("""
        Say what to run. From the repository's root:
          dotnet run --project tests/Nagwag.Bench.Checks -- evals <id>
            plays one conversation again and again and counts how often it went right
            it stops by itself once it has spent {ForOne}
          dotnet run --project tests/Nagwag.Bench.Checks -- evals all
            plays every conversation that way, and stops by itself once it has spent {ForAll}
          dotnet run --project tests/Nagwag.Bench.Checks -- typed
            types 25 lines into the real command line, once, and checks each
          dotnet run --project tests/Nagwag.Bench.Checks -- judge trial
            has the judge mark answers whose right marks we know, and says where it was wrong
            it stops by itself once it has spent {ForTrial}
          dotnet run --project tests/Nagwag.Bench.Checks -- judge trial <id>
            does so only for what that conversation is judged on, and stops by itself once it has spent {ForTrialOfOne}
          dotnet run --project tests/Nagwag.Bench.Checks -- judge <id>
            has the judge mark that conversation's first plays in its newest kept run, and plays nothing itself
            it stops by itself once it has spent {ForJudgingOne}

        Each asks the real model, so each run costs a little. The conversations are:
          {Conversations}
        """)]
    [Holes(typeof(HowToRunHoles))]
    HowToRun,

    [Description("""
        There is no conversation "{Id}". These are the ones there are:
          {Conversations}
        """)]
    [Holes(typeof(NoSuchConversationHoles))]
    NoSuchConversation,

    [Description("""
        There is no key for the model: the setting {Setting} is missing or blank. Nothing was asked.

        This program uses the key of the bench's command line. How to keep one there is in
        docs/guides/ask-the-eye-from-a-terminal.md.
        """)]
    [Holes(typeof(NoKeyHoles))]
    NoKey,

    [Description("""
        About to ask {Model} (provider {Provider}, thinking {Thinking}). Conversations: {Conversations}. Plays: {Plays}.
        Each play is a new chat with a pretend Eye of its own. It stops by itself once it has spent {Limit}.
        """)]
    [Holes(typeof(StartingHoles))]
    Starting,

    [Description("{Conversation}, {Plays} times:")]
    [Holes(typeof(ConversationStartsHoles))]
    ConversationStarts,

    [Description("{Dollars}, about {Converted}")]
    [Holes(typeof(LimitInBothHoles))]
    LimitInBoth,

    [Description("Play {Play} of {Plays}: every fact met.")]
    [Holes(typeof(PlayPassedHoles))]
    PlayPassed,

    [Description("Play {Play} of {Plays}: missed.")]
    [Holes(typeof(PlayMissedHoles))]
    PlayMissed,

    [Description("  {Fact}: {Reason}")]
    [Holes(typeof(FactMissedHoles))]
    FactMissed,

    [Description("  To \"{Says}\" it said: {Said}")]
    [Holes(typeof(SaidHoles))]
    Said,

    [Description("{Conversation}: {Right} right, of {Measured} measured and {Plays} planned")]
    [Holes(typeof(ConversationOutcomeHoles))]
    ConversationOutcome,

    [Description("{Conversation}: not measured")]
    [Holes(typeof(NotMeasuredHoles))]
    NotMeasured,

    [Description("  {Fact}: met {Met} of {Of}")]
    [Holes(typeof(FactMetHoles))]
    FactMet,

    [Description("Passed: every fact was met in all {Plays} plays.")]
    [Holes(typeof(AllPassedHoles))]
    AllPassed,

    [Description("""
        Not passed: {Missed} of {Plays} plays missed a fact.
        They were of: {Conversations}
        """)]
    [Holes(typeof(SomeMissedHoles))]
    SomeMissed,

    [Description("""
        Not finished, so this is no pass and no fail. Measured: {Measured} of {Plays} plays.
        {Reason}
        """)]
    [Holes(typeof(NotFinishedHoles))]
    NotFinished,

    [Description("The whole run, with the model's own words, is kept in {File}")]
    [Holes(typeof(KeptInHoles))]
    KeptIn,

    [Description("""
        The run couldn't be saved ({Failure}), so nothing more was asked.
        If any of it was saved before, that is still whole in {File}
        """)]
    [Holes(typeof(NotSavedHoles))]
    NotSaved,

    [Description("""
        Requests that failed after they were asked: {Failed}.
        What they cost isn't known, so the run cost at least the amount above.
        """)]
    [Holes(typeof(RequestsFailedHoles))]
    RequestsFailed,

    [Description("It reached its spending limit, {Limit}, so nothing more was asked.")]
    [Holes(typeof(LimitReachedHoles))]
    LimitReached,

    [Description("""
        What a request to {Model} costs isn't known, so the spending limit can't hold and nothing more was asked.
        The prices are in src/Nagwag.Bench.Cli/prices.json.
        """)]
    [Holes(typeof(PriceUnknownHoles))]
    PriceUnknown,

    [Description("""
        The model couldn't be reached ({Failure}).
        Check that this computer is online, and that the setting Llm:Profiles names the right address.
        """)]
    [Holes(typeof(ModelNotReachedHoles))]
    ModelNotReached,

    [Description("""
        It broke off before everything was measured ({Failure}).
        If the model refused, check the key and the account. Its own words aren't shown, since they can repeat the key.
        """)]
    [Holes(typeof(PlayBrokeOffHoles))]
    PlayBrokeOff,

    [Description("""
        The agent can't use the Eye's tools: {Reason}
        This program never accepts a tool's words for you. How you do it yourself is in
        docs/guides/ask-the-eye-from-a-terminal.md.
        """)]
    [Holes(typeof(ToolsNotReadyHoles))]
    ToolsNotReady,

    [Description("You stopped it.")] StoppedByHand,

    [Description("What answers at {Address} doesn't say that all its parts are pretend, so it gets no order.")]
    [Holes(typeof(NotPretendHoles))]
    NotPretend
}

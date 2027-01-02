using System.ComponentModel;
using LouisAgent.Abstractions.Messages;
using Nagwag.Bench.Checks.Messages.Holes;
using Nagwag.Bench.Checks.Messages.Holes.Plays;
using Nagwag.Bench.Checks.Messages.Holes.Replays;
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
          dotnet run --project tests/Nagwag.Bench.Checks -- looks <folder>
            has the model look twice at each photo (*.jpg) of a folder outside the repository, quickly and in full
            and draws the boxes of each look on a copy of its own; it stops by itself once it has spent {ForLooks}
          dotnet run --project tests/Nagwag.Bench.Checks -- scenes
            writes out the questions about twelve made-up scenes and what they would cost, and asks nothing
          dotnet run --project tests/Nagwag.Bench.Checks -- scenes ask
            asks Haiku those questions, counts what is wrong with the answers, and goes on where it stopped before
            it stops by itself once all its starts together have spent {ForScenes}
          dotnet run --project tests/Nagwag.Bench.Checks -- scenes ask gemma
            asks the Gemma on this computer the same, which costs nothing, and keeps her answers in a file of her own
          dotnet run --project tests/Nagwag.Bench.Checks -- scenes count, or scenes count gemma
            counts the kept answers again by the rules of now, and sets every two forms side by side
            it asks nothing and changes no file
          dotnet run --project tests/Nagwag.Bench.Checks -- scenes ask json+svg, or scenes ask gemma json+svg
            asks only the 72 questions with those two forms together, a trial with a file of its own
            any two of text, json and svg will do, and the first one named stands first
            scenes and scenes count take two forms as their last word too
            it stops by itself once all its starts together have spent {ForPair}
          dotnet run --project tests/Nagwag.Bench.Checks -- scenes ask json off
            asks the 72 questions with that form alone and that effort, off, low, medium or high, in a file of its own
            the model's usual effort isn't asked again, and scenes count json off sets both side by side
            it stops at the same amount
          dotnet run --project tests/Nagwag.Bench.Checks -- replay <id>
            plays the recording of that conversation's newest kept run back to the agent as it is now
            no model is asked, so it costs nothing and needs no key
          dotnet run --project tests/Nagwag.Bench.Checks -- visits <folder> <count> <way> <numbers> <results>
            plays a folder's photos through the watch, with a model on this computer alone, so it costs nothing
          dotnet run --project tests/Nagwag.Bench.Checks -- runtime <wheel>
            puts the spotter's runtime files out of Intel's wheel, or the graphics card's out of
            Microsoft's two packages with "runtime card"; no model is asked
          dotnet run -c Release --project tests/Nagwag.Bench.Checks -- timing <photos> <finder> <threads>
            times the person finder's looks at a folder's photos for about a minute, on this computer's processor
          dotnet run --project tests/Nagwag.Bench.Checks -- warming <minutes> <log>
            reads every 10 seconds how warm your real Eye gets, and stops by itself when its camera gets too warm

        All but visits, scenes alone, scenes ask gemma, scenes count, replay, runtime, timing and warming ask a real
        model that is paid for, so each run of those costs a little. The conversations are:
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

    [Description("""
        There is no kept run of "{Conversation}", so there is nothing to play back.
        Play it first, which asks the real model and costs a little: evals {Conversation}
        The runs are kept in {Folder}
        """)]
    [Holes(typeof(NothingToReplayHoles))]
    NothingToReplay,

    [Description("""
        The newest run of "{Conversation}" can't be read, so nothing was played back. It is {File}
        {Reason}
        To have one that can be, play it again with the real model: evals {Conversation}
        """)]
    [Holes(typeof(ReplayedRunNotReadHoles))]
    ReplayedRunNotRead,

    [Description("""
        The newest run of "{Conversation}" holds no play of it, so nothing was played back. It is {File}
        To have one that does, play it again with the real model: evals {Conversation}
        """)]
    [Holes(typeof(NoPlayToReplayHoles))]
    NoPlayToReplay,

    [Description("""
        About to play back {Conversation}, {Plays} times, from the recording of
        {File}
        No model is asked and no tool is run, so it costs nothing. It shows whether that recording still fits the agent,
        and whether what it answered then meets the facts as they are now. It never shows what the model would say now.
        """)]
    [Holes(typeof(ReplayStartsHoles))]
    ReplayStarts,

    [Description("""
        The recording doesn't fit the agent any more. {Difference}
        Only a new run with the real model shows what it does now.
        """)]
    [Holes(typeof(RecordingOutgrownHoles))]
    RecordingOutgrown,

    [Description("""
        Played back, the chat went another way than the run's file says, so what the file holds can't be marked.
        Only a new run with the real model shows what it does now.
        """)]
    WentAnotherWay,

    [Description("What answers at {Address} doesn't say that all its parts are pretend, so it gets no order.")]
    [Holes(typeof(NotPretendHoles))]
    NotPretend
}

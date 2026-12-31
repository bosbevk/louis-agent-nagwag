using System.ComponentModel;
using LouisAgent.Abstractions.Messages;
using Nagwag.Bench.Checks.Messages.Holes.Scenes;

namespace Nagwag.Bench.Checks.Messages.Scenes;

/// <summary>What the program says while it asks a model about the written scenes.</summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0009-message-text-as-enum-templates.md">the framework's ADR 0009: message text as enum templates</seealso>
public enum SceneTrialText
{
    [Description("""
        Nothing was asked. All {Requests} questions together would cost about ${About}, a high guess, and
        never more than ${Most}. The trial stops at ${StopsAt}. Each different request is in {Folder}
        To ask them, type "ask" after "scenes".
        """)]
    [Holes(typeof(TrialShownHoles))]
    Shown,

    [Description("""
        About to ask {Model} {Open} questions about made-up scenes, with no picture. {Answered} have an answer already.
        Over every start together it stops before request {MostRequests} is passed, or ${MostUsd}.
        """)]
    [Holes(typeof(TrialStartsHoles))]
    Starts,

    [Description("{Key}: {Ending} {Words}")]
    [Holes(typeof(TrialAnsweredHoles))]
    Answered,

    [Description("""
        {Form}: {Answers} answers, {Right} of the 24 scenes right in two rounds of three. Wrong endings {WrongEndings},
          news without words {Wordless}, maybe told as sure {MaybeToldAsSure}, sure told as maybe {SureToldAsMaybe},
          made up {Invented}, clothes given {ClothesGiven}, unknown ids {UnknownIds},
          took or stole {TookOrStole}.
          Not counted as wrong: told what isn't {ToldWhatIsNot}, came as text and not as a call {Printed},
          {Words} words an answer that says anything, and {TooLong} of over {MostWords} words.
          On average {TokensIn} tokens in, {TokensOut} out and {Seconds} s. Together ${Usd}.
        """)]
    [Holes(typeof(FormTallyHoles))]
    FormTally,

    [Description("""
        Stopped before the next request: {Requests} of at most {MostRequests} were sent, and ${Spent} of at most
        ${MostUsd} is spent.
        """)]
    [Holes(typeof(TrialStoppedHoles))]
    LimitReached,

    [Description("There is no price for {Model} in the price table, so nothing was asked.")]
    [Holes(typeof(TrialModelHoles))]
    NoPrice,

    [Description("The settings would ask another model than this trial is for, so nothing was asked.")]
    OtherModel,

    [Description("The settings give this local model an address on another computer, so nothing was asked.")]
    NotOnThisComputer,

    [Description("A request held something of a picture, so it wasn't sent.")]
    HoldsAPicture,

    [Description("The watchman's instructions have other parts than this trial changes, so nothing was asked.")]
    VoiceOutgrown
}

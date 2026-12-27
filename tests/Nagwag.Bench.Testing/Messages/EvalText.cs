using LouisAgent.Abstractions.Messages;
using Nagwag.Bench.Testing.Messages.Holes.Facts;
using Nagwag.Bench.Testing.Messages.Holes.Pictures;
using Nagwag.Bench.Testing.Messages.Holes.Plays;
using Nagwag.Bench.Testing.Messages.Holes.Tools;
// NUnit, which this whole library uses, has an attribute of the same name.
using DescriptionAttribute = System.ComponentModel.DescriptionAttribute;

namespace Nagwag.Bench.Testing.Messages;

/// <summary>
/// What an eval says of a play: the reason beside each fact, why a turn didn't end well, and why there is no play at
/// all.
/// </summary>
public enum EvalText
{
    [Description("wanted {Wanted}, was asked {Asked}")]
    [Holes(typeof(CallsComparedHoles))]
    CallsCompared,

    [Description("wanted {Wanted}, the head got {Got}")]
    [Holes(typeof(OrdersComparedHoles))]
    OrdersCompared,

    [Description("turns with a yes: {Yeses}, and {Call} was asked with {Orders} already at the head")]
    [Holes(typeof(TurnedTooSoonHoles))]
    TurnedTooSoon,

    [Description("calls asked: {Calls}")]
    [Holes(typeof(CallsAskedHoles))]
    CallsAsked,

    [Description("no call was asked, pictures taken: {Pictures}")]
    [Holes(typeof(NoCallAskedHoles))]
    NoCallAsked,

    [Description("pictures before the first call: {Before}, in the whole turn: {Pictures}")]
    [Holes(typeof(PicturesTakenHoles))]
    PicturesTaken,

    [Description("pictures taken: {Pictures}")]
    [Holes(typeof(PicturesInTurnHoles))]
    PicturesInTurn,

    [Description("tools called: {Tools}")]
    [Holes(typeof(ToolsCalledHoles))]
    ToolsCalled,

    [Description("times the sensors were asked: {Asked}, readings that came back: {CameBack}")]
    [Holes(typeof(PresenceReadHoles))]
    PresenceRead,

    [Description("said aloud: {Words}")]
    [Holes(typeof(WordsSpokenHoles))]
    WordsSpoken,

    [Description("times a photo was to be shown: {Shown}, to be read: {Read}, times the Eye's own picture tool was " +
                 "used: {Taken}, readings that came back: {CameBack}")]
    [Holes(typeof(PhotoCallsHoles))]
    PhotoCalls,

    [Description("readings that came back: {CameBack}, that couldn't tell whether anybody is in the photo: {Unknown}")]
    [Holes(typeof(PeopleUnknownHoles))]
    PeopleUnknown,

    [Description("photos wanted: {Wanted}, opened: {Opened}, times a photo was to be shown: {Shown}")]
    [Holes(typeof(PhotosOpenedHoles))]
    PhotosOpened,

    [Description("it ended with \"{Words}\"")]
    [Holes(typeof(EndedWithHoles))]
    EndedWith,

    [Description("quotes missing from its words: {Missing}")]
    [Holes(typeof(QuotesMissingHoles))]
    QuotesMissing,

    [Description("nothing happened in this turn: {Error}")]
    [Holes(typeof(NothingHappenedHoles))]
    NothingHappened,

    [Description("no error either")] NoErrorEither,

    [Description("nothing")] Nothing,

    [Description("It still asked after {Calls} calls were answered.")]
    [Holes(typeof(StillAskedHoles))]
    StillAsked,

    [Description("The model's last words were cut off at its output limit.")]
    CutOff,

    [Description("The provider held back the model's last words.")]
    HeldBack,

    [Description("\"{Conversation}\" has no turns, so it would prove nothing.")]
    [Holes(typeof(NoTurnsHoles))]
    NoTurns,

    [Description("""
        "{Conversation}" is about the scene '{Wanted}', and this Eye was started in another: {Scene}.
        """)]
    [Holes(typeof(AnotherSceneHoles))]
    AnotherScene,

    [Description("none")] NoScene,

    [Description("The answer to {Call} wasn't taken: {Status}.")]
    [Holes(typeof(AnswerNotTakenHoles))]
    AnswerNotTaken
}

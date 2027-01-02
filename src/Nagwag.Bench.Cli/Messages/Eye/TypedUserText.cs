using System.ComponentModel;
using LouisAgent.Abstractions.Messages;
using Nagwag.Bench.Cli.Messages.Eye.Holes.Lines;
using Nagwag.Bench.Cli.Messages.Eye.Holes.Photos;

namespace Nagwag.Bench.Cli.Messages.Eye;

/// <summary>What the chat answers to a line that never reaches the AI.</summary>
public enum TypedUserText
{
    [Description("""
Quiet now: until you type listen, no lines and no photos by themselves. I'll still tell you if I can't hear the Eye.
""")]
    Quiet,

    [Description("Listening again.")] Listening,

    [Description("This Eye has no sensor I can listen to.")]
    NoSensor,

    [Description("I can't hear the Eye right now, so what you typed didn't run, and a waiting question counts as no.")]
    EyeAway,

    [Description("Here it is, from {At}.")]
    [Holes(typeof(AtHoles))]
    PhotoShownFrom,

    [Description("There is no photo yet. Ask me for one, and I'll take it.")]
    NoPhotoYet,

    [Description("I don't keep that photo any more, so I can't open it.")]
    PhotoLetGo,

    [Description("Here it is with the marks.")]
    PhotoMarked,

    [Description("I couldn't point at them on the photo.")]
    NobodyMarked,

    [Description("I couldn't point at anybody on the photo.")]
    NoBox,

    [Description("I couldn't point at everything on the photo.")]
    SomethingUnmarked,

    [Description("I couldn't point at {Unmarked}.")]
    [Holes(typeof(UnmarkedHoles))]
    ThisUnmarked,

    [Description("I couldn't open that photo here.")]
    PhotoNotShown,

    [Description("The photos are on your screen, each under its day and time.")]
    PhotosOnScreen,

    [Description("I couldn't open those photos here.")]
    PhotosNotShown,

    [Description("Photos from the Eye")] PageTitle,

    [Description("Try it again in a moment.")]
    TryAgain,

    [Description("This chat is over. What you just typed was not run.")]
    ChatIsOver
}

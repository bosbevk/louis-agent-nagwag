using System.ComponentModel;
using LouisAgent.Abstractions.Messages;
using Nagwag.Packs.Watch.Messages.PhotoLog.Holes;

namespace Nagwag.Packs.Watch.Messages.PhotoLog;

/// <summary>
/// What the log keeps of the photos that open by themselves: one line for each movement that both sensors noticed, but
/// none for one that comes too soon after a photo opened. Beside them, a photo the Eye refused has one line with the
/// Eye's words, whoever asked for it, since no person and no AI reads them. So has each time the Eye holds no camera
/// open for a watch, by its codes. No line says where a photo is.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0009-message-text-as-enum-templates.md">the framework's ADR 0009: message text as enum templates</seealso>
public enum PhotoLogMessage
{
    [Description("The photo by itself for the movement of {MovementAtUtc}: {Outcome}.")]
    [Holes(typeof(PhotoHoles))]
    Photo,

    [Description("The photo by itself for the movement of {MovementAtUtc} was lost to a fault of our own ({Fault}).")]
    [Holes(typeof(PhotoFaultHoles))]
    PhotoFault,

    [Description("""
        Another Eye answers now, so the listening stopped. This chat notices nothing more, so open it again.
        """)]
    AnotherEye,

    [Description("The camera took no photo. The Eye said: {Said}")]
    [Holes(typeof(EyeSaidHoles))]
    EyeSaid,

    [Description("""
        The Eye holds no camera open for a photo every half second now. Its state: {State}. Its reason: {Reason}.
        """)]
    [Holes(typeof(WatchClosedHoles))]
    WatchClosed,

    [Description("The Eye didn't let in the ask for a photo every half second. It said: {Code}.")]
    [Holes(typeof(WatchKeptOutHoles))]
    WatchKeptOut,

    [Description("no code")] NoCode,

    [Description("opened")] Opened,

    [Description("the camera was asked, but no photo arrived")]
    DidntArrive,

    [Description("the camera was asked, and the Eye said no")]
    Refused,

    [Description("the camera was asked, but the Eye broke it off since its state changed")]
    CutOff,

    [Description("it came, but couldn't be opened here")]
    CouldntOpen,

    [Description("not asked for, since no photo can be opened here")]
    NoScreen,

    [Description("not asked for, since its time was over before its turn came")]
    NoTurn,

    [Description("not asked for, since the Eye couldn't be reached")]
    EyeLost,

    [Description("not asked for, since the Eye's health couldn't be read")]
    HealthUnread,

    [Description("not asked for, since nobody could read which Eye this is when the chat opened")]
    OpeningUnread,

    [Description("not asked for, since the Eye doesn't say that its camera is a pretend one")]
    RealCamera,

    [Description("not asked for, since the Eye opened no event for it")]
    NoEvent,

    [Description("not asked for, since the Eye's newest event already had its one try")]
    UsedEvent,

    [Description("not shown, since quiet was asked for meanwhile")]
    Quiet
}

using System.ComponentModel;
using LouisAgent.Abstractions.Messages;
using Nagwag.Bench.Cli.Messages.Holes.Opening;
using Nagwag.Bench.Cli.Messages.LinesLog.Holes;
using Nagwag.Bench.Cli.Messages.LinesLog.Holes.Shown;

namespace Nagwag.Bench.Cli.Messages.LinesLog;

/// <summary>
/// What the log keeps of the chat's lines: of a line it couldn't say, or one of the watchman's that reached the screen,
/// never its words, and of the line to the Eye, what ssh wrote.
/// </summary>
public enum LinesLogMessage
{
    [Description("A line of the chat's own was lost to a fault of ours ({Fault}). The lines go on.")]
    [Holes(typeof(LineFaultHoles))]
    LineLost,

    [Description("The chat's own lines stopped for a fault of ours ({Fault}). Open the chat again to have them back.")]
    [Holes(typeof(LineFaultHoles))]
    LinesEnded,

    [Description("A line of the watchman's reached the screen: {Kind}, of the movement of {MovementAtUtc}. Its " +
                 "photo: {PhotoAtUtc}.")]
    [Holes(typeof(LineShownHoles))]
    LineShown,

    [Description("{TakenAtUtc}, the newest of a set of photos")]
    [Holes(typeof(PhotoOfASetHoles))]
    PhotoOfASet,

    [Description("A line for the person, {Milliseconds} ms after the one before.")]
    [Holes(typeof(LineGapHoles))]
    LineGap,

    [Description("who is there at first sight")] ShownFirstSight,

    [Description("what the AI said")] ShownWords,

    [Description("the people in the photo")] ShownPeople,

    [Description("why nobody can say what moved")] ShownNoLook,

    [Description("that he can see again")] ShownSeesAgain,

    [Description("that he can look again")] ShownCreditBack,

    [Description("none")] NoPhotoTime,

    [Description("ssh, on the line to the Eye, wrote: {Said}")]
    [Holes(typeof(SshSaidHoles))]
    SshSaid,

    [Description("The Eye didn't answer as an Eye when it was asked how it is ({Failure}). By hand the line to it " +
                 "is: ssh -N -o ExitOnForwardFailure=yes -L 127.0.0.1:5100:127.0.0.1:5100 " +
                 "nagwag-eye@nagwag-eye.local. To try without an Eye, start the pretend one. Both are in " +
                 "docs/guides/ask-the-eye-from-a-terminal.md.")]
    [Holes(typeof(PretendPartsUnreadHoles))]
    NoAnswerAtStart,

    [Description("The line to the Eye dropped, so it is opened again.")]
    LineDropped,

    [Description("The line to the Eye is open again.")]
    LineOpenedAgain,

    [Description("This program ships no yes to this Eye's tools, whose hash is {Hash}, and no setting of yours " +
                 "says yes to them. It was refused: {Said}")]
    [Holes(typeof(UnknownEyeHoles))]
    UnknownEye,

    [Description("The yes to this Eye's tools is your own, from {Setting}.")]
    [Holes(typeof(HashSettingHoles))]
    YesIsThePersons,

    [Description("The yes to this Eye's tools came with this program.")]
    YesIsTheReleases,

    [Description("{Setting} holds something that is no hash, so it says yes to no Eye.")]
    [Holes(typeof(HashSettingHoles))]
    OwnYesIsNoHash
}

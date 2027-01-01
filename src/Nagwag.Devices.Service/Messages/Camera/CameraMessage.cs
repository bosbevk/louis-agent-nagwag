using System.ComponentModel;
using LouisAgent.Abstractions.Messages;
using Nagwag.Devices.Service.Messages.Camera.Holes.Notes;
using Nagwag.Devices.Service.Messages.Camera.Holes.Notes.Openings;
using Nagwag.Devices.Service.Messages.Camera.Holes.Programs;
using Nagwag.Devices.Service.Messages.Camera.Holes.Watching;

namespace Nagwag.Devices.Service.Messages.Camera;

/// <summary>
/// What the device logs about the camera's driver: a line for each thing it finds, a failed still and a lost camera
/// told by the cause, alone or with what came with the failure.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0009-message-text-as-enum-templates.md">the framework's ADR 0009: message text as enum templates</seealso>
public enum CameraMessage
{
    [Description("A still failed, for a reason the camera's driver didn't name.")]
    StillFailed,

    [Description("A still failed: the program that takes it couldn't start.")]
    StillStartFailed,

    [Description("A still failed: the program that takes it ended with a failure.")]
    StillExitFailed,

    [Description("A still failed: the board had too little memory free for the camera's pictures.")]
    StillNoMemory,

    [Description("A still failed: another process on the board holds the camera.")]
    CameraHeldElsewhere,

    [Description("A still failed: what came back is no whole picture.")]
    StillNotWhole,

    [Description("A still failed: it passed the most a still may weigh, so it was stopped.")]
    StillOversized,

    [Description("""
        A still failed: the camera gave a picture whose own time is missing or can't be right, so nobody can say
        when it was taken.
        """)]
    StillTimeInvalid,

    [Description("A still failed: it ran past its time, so it was stopped.")]
    StillTimedOut,

    [Description("A still failed: something went wrong while it was read. The program that takes it is gone.")]
    StillReadFailed,

    [Description("""
        A still failed: the program that takes it couldn't be ended, so it may still hold the camera. Every still is
        refused at least until it is gone.
        """)]
    StillUnreapable,

    [Description("A still came back after one had failed, so the camera proved itself again.")]
    ModuleProvedAgain,

    [Description("""
        The camera was stopped, too hot or with nobody able to tell how warm it was. It has rested, so it took one
        picture by itself to read that. Nobody gets that picture.
        """)]
    CoolingPhotoTaken,

    [Description("""
        A look at the camera's power, one of those that watch its heat every 10 seconds, broke, so nobody knows what
        it found. The next one comes all the same. This is said once, until a look has ended well.
        """)]
    RoundBroke,

    [Description("""
        The camera's stop ended with the program that takes a still not seen gone, so it may still hold the camera.
        """)]
    ChildOutlivedStop,

    [Description("""
        The camera's sensor gave no time for a picture, so pictures are stamped with the moment just before each was
        asked for.
        """)]
    SensorTimeMissing,

    [Description("""
        The camera's sensor gave a picture the time {SensorTimeUtc}, outside the call that took it, so the picture is
        stamped with the moment just before it was asked for.
        """)]
    [Holes(typeof(SensorTimeOutsideCallHoles))]
    SensorTimeOutsideCall,

    [Description("""
        The camera began to open at {BeganAtUtc}. Its first picture came after {FirstPicture} s, and its light had
        settled after {LightSettled} s.
        """)]
    [Holes(typeof(CameraOpenedHoles))]
    CameraOpened,

    [Description("""
        The camera began to open at {BeganAtUtc}. Its first picture came after {FirstPicture} s, and it closed before
        its light had settled.
        """)]
    [Holes(typeof(CameraOpenedUnsettledHoles))]
    CameraOpenedUnsettled,

    [Description("The camera began to open at {BeganAtUtc}. It closed before its first picture came.")]
    [Holes(typeof(CameraOpenedInVainHoles))]
    CameraOpenedInVain,

    [Description("""
        The open camera is lost: {Cause}. Every picture is refused until the camera has proved itself again.
        """)]
    [Holes(typeof(CameraLostHoles))]
    CameraLost,

    [Description("""
        The camera stays switched on, though its program is gone. Every picture is refused until it is seen off and
        a trial picture has come back.
        """)]
    CameraStaysOn,

    [Description("""
        A camera program is still there: {Program}, number {Pid}, its memory {FirstBytes}, then {SecondBytes}. No
        picture is taken while it is there.
        """)]
    [Holes(typeof(ProgramHoldsCameraHoles))]
    ProgramHoldsCamera,

    [Description("""
        The camera can't be closed: {Program}, number {Pid}, holds no memory in two looks and can't end. No picture is
        taken. Restart the whole Pi, not only the service.
        """)]
    [Holes(typeof(ProgramWontEndHoles))]
    ProgramWontEnd,

    [Description("unknown")]
    MemoryUnknown,

    [Description("{Line} The failure: {Error}")]
    [Holes(typeof(NoteFailedHoles))]
    NoteFailed,

    [Description("""
        A trial picture, taken to see whether the camera works again, broke with no part at fault: {Error}. The camera
        stays down until a trial comes back, and this is said once until then.
        """)]
    [Holes(typeof(TrialBrokeHoles))]
    TrialBroke,

    [Description("""
        The look at whether a failed camera is due a trial picture broke: {Error}. The camera stays as it was, and is
        looked at again every {Period}. This is said once, until a look has ended well.
        """)]
    [Holes(typeof(LookBrokeHoles))]
    LookBroke,

    [Description("""
        A look at whether a watch may have the camera open broke: {Error}. The camera is let go, and the next look comes
        all the same. This is said once, until a look has ended well.
        """)]
    [Holes(typeof(WatchLookBrokeHoles))]
    WatchLookBroke,

    [Description("""
        Opening, holding or closing the camera for a watch broke with no part at fault: {Error}. It is tried again
        after a rest. This is said once, until the camera was held open and closed again without that.
        """)]
    [Holes(typeof(WatchHoldBrokeHoles))]
    WatchHoldBroke,

    [Description("""
        A watch wants the camera open, but it has only just closed, and its rest ends in {Seconds} s. There are
        no half-second photos until then. This is said once for each rest.
        """)]
    [Holes(typeof(WatchWaitsForRestHoles))]
    WatchWaitsForRest
}

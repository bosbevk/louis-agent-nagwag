using System.ComponentModel;
using LouisAgent.Abstractions.Messages;
using Nagwag.Devices.Service.Messages.Camera.Holes;
using Nagwag.Devices.Service.Messages.Camera.Holes.Pace;
using Nagwag.Devices.Service.Messages.Camera.Holes.WithoutMotors;

namespace Nagwag.Devices.Service.Messages.Camera;

/// <summary>What the camera's tools answer a caller in words, read by the model that called them.</summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0009-message-text-as-enum-templates.md">the framework's ADR 0009: message text as enum templates</seealso>
public enum CameraToolMessage
{
    [Description("""
        The camera can't turn its {Axis} to {Degrees} degrees, only {MinDegrees} to {MaxDegrees}. It did not move.
        """)]
    [Holes(typeof(AimPastLimitHoles))]
    AimPastLimit,

    [Description("The camera now faces pan {PanDegrees} and tilt {TiltDegrees} degrees.")]
    [Holes(typeof(CameraAimedHoles))]
    CameraAimed,

    [Description("The camera is still turning its {Axis} to {Degrees} degrees. Ask again once it has stopped.")]
    [Holes(typeof(CameraTurningHoles))]
    CameraTurning,

    [Description("""
        The camera is still turning to pan {PanDegrees} and tilt {TiltDegrees} degrees. Ask again once it has stopped.
        """)]
    [Holes(typeof(CameraAimingHoles))]
    CameraAiming,

    [Description("The camera is taking a picture. Ask again once it has taken it.")]
    CameraCapturing,

    [Description("The camera is judging how light the scene is. Ask again once it has finished.")]
    CameraReadingScene,

    [Description("""
        The camera is busy with another picture, or is just starting or closing. No picture was taken.
        Ask once more in a few seconds; if it is still busy, stop asking and say so.
        """)]
    ModuleBusy,

    [Description("""
        The camera was needed for other work that comes first, so this picture was called off and none was kept.
        Nothing is broken.
        Ask once more in a few seconds; if the camera is still needed, stop asking and say so.
        """)]
    GaveWay,

    [Description("""
        Other work that comes first needs the camera, so this picture wasn't taken. Nothing is broken.
        Ask once more in a few seconds; if the camera is still needed, stop asking and say so.
        """)]
    JobWaiting,

    [Description("""
        The camera takes fewer pictures for now: it is too warm, or can't tell how warm it is. No picture was taken.
        All callers together get at most one picture every {Pace} seconds.
        Seconds left before it takes the next one: {SecondsLeft}. If it takes none then either, stop asking and say so.
        """)]
    [Holes(typeof(TooSoonHoles))]
    TooSoon,

    [Description("The camera's state changed after this call was let in, so the camera wasn't asked. Ask again.")]
    StateChanged,

    [Description("""
        The picture is {Bytes} bytes, more than the {MaxBytes} bytes the camera keeps in all. It was not kept.
        """)]
    [Holes(typeof(FrameTooLargeHoles))]
    FrameTooLarge,

    [Description("Taken at {TakenAtUtc}, facing pan {PanDegrees} and tilt {TiltDegrees} degrees.")]
    [Holes(typeof(FrameTakenHoles))]
    FrameTaken,

    [Description("Taken at {TakenAtUtc}, by a camera that can't turn.")]
    [Holes(typeof(FrameTakenFixedHoles))]
    FrameTakenFixed,

    [Description("The louis-agent Eye strip is switched off on this Eye, so this photo has none.")]
    StripSwitchedOff,

    [Description("The louis-agent Eye strip couldn't be put on this photo. The photo itself is complete.")]
    StripNotPutOn
}

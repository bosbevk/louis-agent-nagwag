using System.ComponentModel;
using LouisAgent.Abstractions.Messages;
using Nagwag.Devices.Service.Messages.Control.Holes;
using Nagwag.Devices.Service.Messages.Control.Holes.Lights;
using Nagwag.Devices.Service.Messages.Control.Holes.Presence;

namespace Nagwag.Devices.Service.Messages.Control;

/// <summary>
/// What the camera's controller logs about an input that changed nothing, its own work failing, its presence
/// sampling failing and coming back, each presence change it hears, its event flow lost, open again, or ended, and
/// why its lights stayed as they were as Verification began.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0009-message-text-as-enum-templates.md">the framework's ADR 0009: message text as enum templates</seealso>
public enum ControllerMessage
{
    [Description("The camera in {State} has no row for {Input}, so its state stays as it is.")]
    [Holes(typeof(InputRefusedHoles))]
    InputRefused,

    [Description("""
        {Input} was made in the camera's state {Generation}, but the camera is in state {Current} now, so it was
        dropped.
        """)]
    [Holes(typeof(StaleInputDroppedHoles))]
    StaleInputDropped,

    [Description("""
        The camera's own work in {State} failed with no part at fault ({Failure}: {Error}), so it rests and runs again.
        """)]
    [Holes(typeof(WorkFailedHoles))]
    WorkFailed,

    [Description("""
        The camera's own work in {State} failed four times ({Failure}), so it is held until the camera's state changes.
        """)]
    [Holes(typeof(WorkHeldHoles))]
    WorkHeld,

    [Description("""
        Presence sampling failed with no part at fault ({Error}); each sample is no evidence until one reads again.
        """)]
    [Holes(typeof(PresenceSamplingFailedHoles))]
    PresenceSamplingFailed,

    [Description("Presence sampling reads again.")]
    PresenceSamplingRecovered,

    [Description("Presence changed in {State}: {Change}, with the radar {Radar} and the heat sensor {HeatSensor}.")]
    [Holes(typeof(PresenceChangedHoles))]
    PresenceChanged,

    [Description("""
        The event flow lost its connection to the siren's board ({Error}), so the camera opens it again, waiting one,
        two, then four seconds between tries, until it opens.
        """)]
    [Holes(typeof(EventFlowLostHoles))]
    EventFlowLost,

    [Description("The event flow is open again, and the camera reads it.")]
    EventFlowRecovered,

    [Description("""
        The event flow ended while the camera still read it, which a board's flow never does, so the camera's
        controller stopped.
        """)]
    EventFlowEnded,

    [Description("The lights were already on as Verification began, so the scene wasn't read and they stay on.")]
    LightsAlreadyLit,

    [Description("The scene is light enough as Verification began, so the lights stay off.")]
    SceneLightEnough,

    [Description("The camera couldn't judge the scene's light as Verification began, so the lights stay off.")]
    SceneUnknown,

    [Description("A caller switched the lights in this Verification, so the camera leaves them as they are.")]
    CallerSwitchedLights,

    [Description("Verification ended before the camera decided on its lights, so they stay as they are.")]
    VerificationEndedBeforeScene,

    [Description("""
        The lights' output couldn't be read back as Verification began, so the camera leaves them as they are.
        """)]
    LightsOutputUnreadable,

    [Description("""
        The lights aren't ok as Verification began ({Parts}), so the camera neither read the scene nor switched them
        on.
        """)]
    [Holes(typeof(LightsNotOkHoles))]
    LightsNotOk,

    [Description("The lights' driver refused to switch them on in Verification ({Reason}), so they stay off.")]
    [Holes(typeof(LightsOnRefusedHoles))]
    LightsOnRefused,

    [Description("""
        The camera's lights work in {State} failed with no part at fault ({Error}), so the lights stay as they are.
        """)]
    [Holes(typeof(LightsWorkFailedHoles))]
    LightsWorkFailed
}

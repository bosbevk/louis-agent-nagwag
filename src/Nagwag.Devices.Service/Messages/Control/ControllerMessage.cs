using System.ComponentModel;
using LouisAgent.Abstractions.Messages;
using Nagwag.Devices.Service.Messages.Control.Holes;

namespace Nagwag.Devices.Service.Messages.Control;

/// <summary>
/// What the camera's controller logs about an input that changed nothing, its own work failing, and its presence
/// sampling failing and coming back.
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
    PresenceSamplingRecovered
}

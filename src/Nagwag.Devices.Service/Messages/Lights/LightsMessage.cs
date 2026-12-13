using System.ComponentModel;
using LouisAgent.Abstractions.Messages;
using Nagwag.Devices.Service.Messages.Lights.Holes;

namespace Nagwag.Devices.Service.Messages.Lights;

/// <summary>
/// What the device logs about the infrared lights: a line for each cause their protection notes, alone or with the
/// failure that came with it; a line for each switch that succeeded; and the words of the defect thrown when the
/// lights' tool is given an output its call wasn't let in for, or its call comes with no action at all, which the
/// gate logs.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0009-message-text-as-enum-templates.md">the framework's ADR 0009: message text as enum templates</seealso>
public enum LightsMessage
{
    [Description("The lights are locked out: their protection history is missing, unreadable or damaged.")]
    HistoryUnreadable,

    [Description("The lights are locked out: they may have been on when the program last stopped.")]
    InterruptedSession,

    [Description("The lights are locked out: too many over-current trips within the window.")]
    RepeatedOverCurrent,

    [Description("The lights are locked out: too many heat trips within the window.")]
    RepeatedHeat,

    [Description("The lights are locked out: a save their protection needed failed.")]
    SaveFailed,

    [Description("The lights are locked out: the last recommissioning was never confirmed on the disk.")]
    RecommissioningUnconfirmed,

    [Description("The lights tripped on over-current; the trip clears at the next start.")]
    OverCurrentTrip,

    [Description("The lights tripped on heat, counted toward a lockout.")]
    HeatTrip,

    [Description("The program stopped while the lights were still cooling after use, counted as one heat trip.")]
    CoolingInterrupted,

    [Description("The lights are held off: their board is too hot from the weather, uncounted.")]
    AmbientHold,

    [Description("The lights' board passed the LEDs' rated temperature; the exposure is recorded.")]
    Exposure,

    [Description("""
                 The lights read back on, or drew current, while they were meant to be dark: their inhibit is
                 asserted, and they stay locked out until a person recommissions them.
                 """)]
    LitWhileOff,

    [Description("The lights' driver lost sight of their hardware, so they are held off.")]
    MonitoringLost,

    [Description("The lights' current isn't measured, so they are held off until their driver reads it again.")]
    CurrentUnmeasured,

    [Description("""
        The lights' inhibit failed while their driver had lost sight of them lit, so they may still give light; it is
        asserted again at each check of the watchdog, and the lights are held as a hardware fault.
        """)]
    InhibitFailed,

    [Description("""
        The lights had no history, so a first one was installed after their check, and their lockout is cleared.
        """)]
    Installed,

    [Description("The lights were recommissioned, and their lockout is cleared.")]
    Recommissioned,

    [Description("The lights' recommissioning failed, and nothing was cleared.")]
    RecommissioningFailed,

    [Description("""
        The lights' recommissioning may not have reached the disk, so they stay locked out and the next start
        decides.
        """)]
    RecommissioningUncertain,

    [Description("{Line} The failure: {Error}")]
    [Holes(typeof(NoteFailedHoles))]
    NoteFailed,

    [Description("The lights were switched {Output}, asked by the {Requester}.")]
    [Holes(typeof(SwitchedHoles))]
    Switched,

    [Description("""
        The lights' tool was given {Output}, but its call was let in for {Action}, so the lights weren't asked.
        """)]
    [Holes(typeof(NotTheAdmittedActionHoles))]
    NotTheAdmittedAction,

    [Description("""
        The lights' tool was given {Output}, but its call came with no action from the gate, so the lights weren't
        asked.
        """)]
    [Holes(typeof(NoAdmittedActionHoles))]
    NoAdmittedAction,

    [Description("""
        The camera's controller asked for the lights on as a caller's switch, which skips its own checks, so the
        lights weren't asked.
        """)]
    ControllerOnAsASwitch
}

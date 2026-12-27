using System.ComponentModel;
using LouisAgent.Abstractions.Messages;
using Nagwag.Devices.Service.Messages.Presence.Holes;

namespace Nagwag.Devices.Service.Messages.Presence;

/// <summary>
/// What the device logs about the presence sensor's driver: a line for each cause its watch over the heat sensor and
/// the radar notes, alone or with the failure that came with it.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0009-message-text-as-enum-templates.md">the framework's ADR 0009: message text as enum templates</seealso>
public enum PresenceMessage
{
    [Description("The heat sensor's line stayed high past its bound: a fault, counted toward its lockout.")]
    HeatSensorStuckHigh,

    [Description("The heat sensor's line read low through its clearing hold, so the heat sensor recovered.")]
    HeatSensorRecovered,

    [Description("""
        The heat sensor is locked out: too many faults within the window, so it stays down until the service restarts.
        """)]
    HeatSensorLockedOut,

    [Description("""
        The heat sensor's line couldn't be read, so the heat sensor is left out until a health check finds it ok.
        """)]
    HeatSensorLineUnreadable,

    [Description("The radar sent no good frame within its stale age, and nothing it sent was refused.")]
    RadarSilent,

    [Description("The radar's frames were refused: a run of them, or some while no good one came.")]
    RadarFramesRefused,

    [Description("The radar is busy with its own noise detection, so it isn't watching the room.")]
    RadarNoiseDetection,

    [Description("The radar's line and its frames said different things for longer than the bound.")]
    RadarCrossCheckFailed,

    [Description("A read of the radar's line failed: noted, but no fault until it lasts.")]
    RadarLineUnreadable,

    [Description("The radar's line couldn't be read for longer than the bound, so the radar gives no response.")]
    RadarLineLost,

    [Description("The radar's serial link was lost and is opened again: no fault of its own.")]
    RadarLinkLost,

    [Description("The radar sent enough good frames in a row, agreeing with its line, so its fault cleared.")]
    RadarRecovered,

    [Description("{Line} The failure: {Error}")]
    [Holes(typeof(NoteFailedHoles))]
    NoteFailed
}

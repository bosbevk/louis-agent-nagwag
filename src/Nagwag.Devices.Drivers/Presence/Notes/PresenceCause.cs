using LouisAgent.Choices;

namespace Nagwag.Devices.Drivers.Presence.Notes;

/// <summary>
/// What the watch over a part of the presence sensor found, as a code the program can log in its own words: the heat
/// sensor's line stuck high, recovered, locked out or unreadable, or the radar gone quiet, garbled, busy, at odds
/// with its line, its line unreadable or lost, its link lost, and recovered.
/// </summary>
public enum PresenceCause
{
    /// <summary>The heat sensor's line stayed high past its bound: a fault, counted toward the lockout.</summary>
    [WireName("heat_sensor_stuck_high")] HeatSensorStuckHigh,

    /// <summary>The heat sensor's line read low for the clearing hold after a shown fault, so it recovered.</summary>
    [WireName("heat_sensor_recovered")] HeatSensorRecovered,

    /// <summary>Too many heat sensor faults within the window: locked out until the service restarts.</summary>
    [WireName("heat_sensor_locked_out")] HeatSensorLockedOut,

    /// <summary>
    /// The heat sensor's line couldn't be read, so the heat sensor is left out until a health check finds it ok.
    /// </summary>
    [WireName("heat_sensor_line_unreadable")]
    HeatSensorLineUnreadable,

    /// <summary>The radar sent no good frame within the stale age, and nothing it sent was refused.</summary>
    [WireName("radar_silent")] RadarSilent,

    /// <summary>The radar's frames were refused: a run of them, or some while no good one came.</summary>
    [WireName("radar_frames_refused")] RadarFramesRefused,

    /// <summary>The radar is busy with its own noise detection, so it isn't watching the room.</summary>
    [WireName("radar_noise_detection")] RadarNoiseDetection,

    /// <summary>The radar's line and its frames said different things for longer than the bound.</summary>
    [WireName("radar_cross_check_failed")] RadarCrossCheckFailed,

    /// <summary>
    /// A read of the radar's line failed after one that worked, or at the start: noted, but no fault until it lasts.
    /// </summary>
    [WireName("radar_line_unreadable")] RadarLineUnreadable,

    /// <summary>The radar's line couldn't be read for longer than the bound, so the radar gives no response.</summary>
    [WireName("radar_line_lost")] RadarLineLost,

    /// <summary>
    /// The radar's serial link was lost and is opened again: no fault of its own, since its frames' age decides that,
    /// but it starts the run of good frames a recovery counts again.
    /// </summary>
    [WireName("radar_link_lost")] RadarLinkLost,

    /// <summary>The radar sent enough good frames in a row, agreeing with its line, so its fault cleared.</summary>
    [WireName("radar_recovered")] RadarRecovered
}

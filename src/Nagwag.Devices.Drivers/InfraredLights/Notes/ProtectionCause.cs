using LouisAgent.Choices;

namespace Nagwag.Devices.Drivers.InfraredLights.Notes;

/// <summary>
/// Why the lights' protection acted, as a code the program can log in its own words: a trip, a hold, one of the four
/// lockouts, or what recommissioning or the watch over the hardware found. A lockout is saved by its wire name.
/// </summary>
public enum ProtectionCause
{
    /// <summary>The history is missing, unreadable or doesn't match its checksum: a lockout.</summary>
    [WireName("history_unreadable")] HistoryUnreadable,

    /// <summary>The lights may have been on when the program last stopped: a lockout.</summary>
    [WireName("interrupted_session")] InterruptedSession,

    /// <summary>Too many over-current trips within the window: a lockout.</summary>
    [WireName("repeated_over_current")] RepeatedOverCurrent,

    /// <summary>Too many heat trips within the window: a lockout.</summary>
    [WireName("repeated_heat")] RepeatedHeat,

    /// <summary>A save that protection needed failed, so the lights are held off until a person looks.</summary>
    [WireName("save_failed")] SaveFailed,

    /// <summary>The last recommissioning's commit was never confirmed on the disk: a lockout.</summary>
    [WireName("recommissioning_unconfirmed")] RecommissioningUnconfirmed,

    /// <summary>One over-current trip, which clears at the next qualification.</summary>
    [WireName("over_current_trip")] OverCurrentTrip,

    /// <summary>A heat trip the lights may have caused, counted toward the lockout.</summary>
    [WireName("heat_trip")] HeatTrip,

    /// <summary>The program stopped while the board was still cooling after use: counted as one heat trip.</summary>
    [WireName("cooling_interrupted")] CoolingInterrupted,

    /// <summary>The board is too hot from the weather, not the lights: on is held off, uncounted.</summary>
    [WireName("ambient_hold")] AmbientHold,

    /// <summary>The board passed the LED's rated temperature: recorded, never a trip.</summary>
    [WireName("exposure")] Exposure,

    /// <summary>
    /// The output read back on, or drew current, while it was meant to be dark: a fault and a lockout.
    /// </summary>
    [WireName("lit_while_off")] LitWhileOff,

    /// <summary>The driver lost sight of its hardware: a read failed, hung or went stale.</summary>
    [WireName("monitoring_lost")] MonitoringLost,

    /// <summary>The lights' current isn't measured, so on is held off until a pass reads it again.</summary>
    [WireName("current_unmeasured")] CurrentUnmeasured,

    /// <summary>The hardware's inhibit threw when the driver lost sight of lit lights; it is asserted again.</summary>
    [WireName("inhibit_failed")] InhibitFailed,

    /// <summary>
    /// No history was found, so a person's recommissioning installed the first one, and cleared the lockout.
    /// </summary>
    [WireName("installed")] Installed,

    /// <summary>A person's recommissioning cleared the lockout.</summary>
    [WireName("recommissioned")] Recommissioned,

    /// <summary>Recommissioning was refused: the hardware wasn't safe, or the history couldn't be kept.</summary>
    [WireName("recommissioning_failed")] RecommissioningFailed,

    /// <summary>Recommissioning's last sync failed, so the next start decides whether it held.</summary>
    [WireName("recommissioning_uncertain")] RecommissioningUncertain
}

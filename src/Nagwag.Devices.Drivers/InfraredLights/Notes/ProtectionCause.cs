namespace Nagwag.Devices.Drivers.InfraredLights.Notes;

/// <summary>
/// Why the lights' protection acted, as a code the program can log in its own words: a trip, a hold, one of the four
/// lockouts, or what recommissioning or the watch over the hardware found.
/// </summary>
public enum ProtectionCause
{
    /// <summary>The history is missing, unreadable or doesn't match its checksum: a lockout.</summary>
    HistoryUnreadable,

    /// <summary>The lights may have been on when the program last stopped: a lockout.</summary>
    InterruptedSession,

    /// <summary>Too many over-current trips within the window: a lockout.</summary>
    RepeatedOverCurrent,

    /// <summary>Too many heat trips within the window: a lockout.</summary>
    RepeatedHeat,

    /// <summary>A save that protection needed failed, so the lights are held off until a person looks.</summary>
    SaveFailed,

    /// <summary>The last recommissioning's commit was never confirmed on the disk: a lockout.</summary>
    RecommissioningUnconfirmed,

    /// <summary>One over-current trip, which clears at the next qualification.</summary>
    OverCurrentTrip,

    /// <summary>A heat trip the lights may have caused, counted toward the lockout.</summary>
    HeatTrip,

    /// <summary>The program stopped while the board was still cooling after use: counted as one heat trip.</summary>
    CoolingInterrupted,

    /// <summary>The board is too hot from the weather, not the lights: on is held off, uncounted.</summary>
    AmbientHold,

    /// <summary>The board passed the LED's rated temperature: recorded, never a trip.</summary>
    Exposure,

    /// <summary>The driver lost sight of its hardware: a read failed, hung or went stale.</summary>
    MonitoringLost,

    /// <summary>A person's recommissioning cleared the lockout.</summary>
    Recommissioned,

    /// <summary>Recommissioning was refused: the hardware wasn't safe, or the history couldn't be kept.</summary>
    RecommissioningFailed,

    /// <summary>Recommissioning's last sync failed, so the next start decides whether it held.</summary>
    RecommissioningUncertain
}

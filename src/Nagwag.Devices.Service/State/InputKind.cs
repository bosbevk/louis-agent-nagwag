namespace Nagwag.Devices.Service.State;

/// <summary>
/// What can happen to the camera that may change its state, by where it comes from: its health, its sensors, its
/// clock, its events and its own work. A promoted event's recorded outcome is replayed as the same kind it was.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0024-choices-are-enums.md">the framework's ADR 0024: choices are enums</seealso>
public enum InputKind
{
    /// <summary>Every required part and capability answered ok.</summary>
    PartsReady,

    /// <summary>A required part or capability is no longer ok.</summary>
    RequiredLost,

    /// <summary>Every required part and capability is ok again.</summary>
    FaultCleared,

    /// <summary>The radar or the heat sensor reports someone.</summary>
    PresenceSensed,

    /// <summary>Neither has reported anyone for the corroboration window.</summary>
    PresenceGone,

    /// <summary>The radar's distance is inside the interaction distance.</summary>
    TargetInZone,

    /// <summary>The target is gone, or past the interaction distance, for the clear window.</summary>
    TargetLeft,

    /// <summary>Recovery's clear period ran out with no presence.</summary>
    ClearPeriodEnded,

    /// <summary>A pending event waits for its turn, read on entering Watching.</summary>
    PendingWaiting,

    /// <summary>A failed piece of the state's ongoing work has waited its pause, and may start again.</summary>
    RetryWork,

    /// <summary>
    /// The state's ongoing work ended on an error that is neither its cancellation nor a hardware fault.
    /// </summary>
    WorkFailed,

    /// <summary>An event was accepted for a closer look.</summary>
    Accepted,

    /// <summary>An event was confirmed real.</summary>
    Confirmed,

    /// <summary>An event couldn't be confirmed.</summary>
    NotConfirmed,

    /// <summary>A danger was confirmed for an event.</summary>
    DangerConfirmed,

    /// <summary>An authorised person asked for alert mode.</summary>
    AlertRequested,

    /// <summary>One cause of the alert was cleared.</summary>
    AlertCleared,

    /// <summary>The camera came back to Watching with an alert cause still open.</summary>
    AlertStanding
}

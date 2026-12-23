using LouisAgent.Choices;

namespace Nagwag.Devices.Drivers.Motors.Notes;

/// <summary>
/// How a turn of the head ended, as a code the program can log in its own words. Each way of ending has its own.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0024-choices-are-enums.md">the framework's ADR 0024: choices are enums</seealso>
public enum HeadFinding
{
    /// <summary>The head faces the aim it was asked for.</summary>
    [WireName("turn_landed")] TurnLanded,

    /// <summary>Its caller gave up, and the head stands still where it was held.</summary>
    [WireName("turn_given_up")] TurnGivenUp,

    /// <summary>A motor stood still beside its aim with no trim left, and was let go.</summary>
    [WireName("turn_missed")] TurnMissed,

    /// <summary>It didn't land in its time, and the head stands still where it was held.</summary>
    [WireName("turn_out_of_time")] TurnOutOfTime,

    /// <summary>A motor stood too far from its pulse for too long, and was let go while the other held.</summary>
    [WireName("turn_stalled")] TurnStalled,

    /// <summary>A motor got too warm, and was let go.</summary>
    [WireName("turn_too_warm")] TurnTooWarm,

    /// <summary>Nobody could say how warm a motor was, so it was let go.</summary>
    [WireName("turn_warmth_unknown")] TurnWarmthUnknown,

    /// <summary>Nobody could say any more where the head stood, and both motors were let go.</summary>
    [WireName("turn_lost_the_position")] TurnLostThePosition,

    /// <summary>A fault of the head ended it, such as a pulse that couldn't be sent.</summary>
    [WireName("turn_faulted")] TurnFaulted,

    /// <summary>The motors have stalled too often, so the head won't turn until its driver starts again.</summary>
    [WireName("turn_locked_out")] TurnLockedOut,

    /// <summary>The head was stopped before the turn had ended.</summary>
    [WireName("turn_stopped")] TurnStopped,

    /// <summary>The loop gave no answer in the call's own time, as when a motor's pulse never comes back.</summary>
    [WireName("turn_unanswered")] TurnUnanswered
}

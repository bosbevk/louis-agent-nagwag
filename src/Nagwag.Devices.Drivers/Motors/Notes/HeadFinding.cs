using LouisAgent.Choices;

namespace Nagwag.Devices.Drivers.Motors.Notes;

/// <summary>
/// How a start or a turn of the head ended, as a code the program can log in its own words. Each way of ending has its
/// own, and one more stands for a fault that no such note tells.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0024-choices-are-enums.md">the framework's ADR 0024: choices are enums</seealso>
public enum HeadFinding
{
    /// <summary>The switch passed its check, the head stands steady and both motors are cool.</summary>
    [WireName("start_passed")] StartPassed,

    /// <summary>The motors' power didn't come, or didn't come back, though the edges ran.</summary>
    [WireName("start_power_never_came")] StartPowerNeverCame,

    /// <summary>The motors' power was still there long after the last edge.</summary>
    [WireName("start_power_stayed_on")] StartPowerStayedOn,

    /// <summary>The motors' power went so soon after the last edge that it could go between two edges.</summary>
    [WireName("start_power_went_too_soon")] StartPowerWentTooSoon,

    /// <summary>An edge couldn't be made, or the wire that senses the power couldn't be read.</summary>
    [WireName("start_supply_line_failed")] StartSupplyLineFailed,

    /// <summary>
    /// Nobody could say in time where the head stands: it didn't stand steady, or an angle's read hung.
    /// </summary>
    [WireName("start_never_steady")] StartNeverSteady,

    /// <summary>A motor couldn't be told to stop, so nobody knows what its pulse does.</summary>
    [WireName("start_stop_failed")] StartStopFailed,

    /// <summary>A motor was too warm, or nobody could say in time how warm it was.</summary>
    [WireName("start_not_known_cool")] StartNotKnownCool,

    /// <summary>Its caller gave up, or the head was stopped, before the start was decided.</summary>
    [WireName("start_given_up")] StartGivenUp,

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
    [WireName("turn_unanswered")] TurnUnanswered,

    /// <summary>A fault found while the head held, or one that a start's or a turn's own note left out.</summary>
    [WireName("fault_while_holding")] FaultWhileHolding
}
